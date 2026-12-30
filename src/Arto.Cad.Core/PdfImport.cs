using UglyToad.PdfPig;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Graphics;

namespace Arto.Cad;

/// <summary>
/// Reads the lines and writing of one page of a PDF. The drawing is in millimetres of paper, to be enlarged by the
/// scale it was plotted at. A scanned page is a picture and has no lines to read.
/// </summary>
public static class PdfImport
{
    public const string Lines = "PDF", Writing = "PDF-TEXT";
    private const long MaxBytes = 64 * 1024 * 1024;
    private const int MostObjects = 400_000;
    private const double Millimetres = 25.4 / 72;

    public static int Pages(string path)
    {
        using var document = Open(path);
        return document.NumberOfPages;
    }

    private static PdfDocument Open(string path)
    {
        if (new FileInfo(path).Length > MaxBytes) throw new InvalidDataException("The PDF is larger than 64 MiB.");
        try { return PdfDocument.Open(path); }
        catch (Exception exception) when (exception is not (OutOfMemoryException or IOException or UnauthorizedAccessException))
        {
            throw new InvalidDataException($"This PDF cannot be read. {exception.Message}");
        }
    }

    public static DxfLoad Read(string path, int number = 1)
    {
        using var document = Open(path);
        if (number < 1 || number > document.NumberOfPages) throw new ArgumentException($"The PDF has pages 1 to {document.NumberOfPages}.");
        try
        {
            var page = document.GetPage(number);
            var drawing = new Drawing { Units = "mm", TextHeight = 2.5 };
            var layers = Layers(page);
            void Put(Entity entity, string layer)
            {
                if (drawing.Entities.Count >= MostObjects) throw new InvalidDataException("The PDF page has too many objects.");
                if (!drawing.Layers.Any(l => l.Name == layer)) drawing.SetLayer(new(layer, 7));
                drawing.Add(entity with { Layer = layer });
            }
            foreach (var path1 in page.Paths.Where(p => !p.IsClipping && (p.IsStroked || p.IsFilled)))
            {
                var layer = layers.GetValueOrDefault(Key(path1)) ?? Lines;
                foreach (var entity in Shapes(path1)) Put(entity, layer);
            }
            // Pieces of curves drawn one stroke at a time are put together again.
            Join(drawing);
            var lines = drawing.Entities.Count;
            foreach (var word in page.GetWords())
            {
                var box = word.BoundingBox;
                var height = Math.Max(word.Letters.Max(l => l.PointSize) * 0.7, 0.5) * Millimetres;
                if (word.Text.Trim().Length > 0) Put(new TextEntity(At(box.BottomLeft), height, box.Rotation * Math.PI / 180, word.Text), Writing);
            }
            if (lines == 0)
                throw new InvalidDataException(page.NumberOfImages > 0 ? "This PDF page is a picture, such as a scan, and has no lines to read." : "This PDF page has no lines on it.");
            if (drawing.Layers.Count == 0) drawing.SetLayer(new("0", 7));
            drawing.CurrentLayer = drawing.Layers[0].Name;
            return new(drawing, 0, false);
        }
        // A damaged page fails in many ways inside the reader.
        catch (Exception exception) when (exception is not (OutOfMemoryException or InvalidDataException))
        {
            throw new InvalidDataException($"This PDF page cannot be read. {exception.Message}");
        }
    }

    // The layers the program that plotted it kept, by the first point and length of what is on them.
    private static Dictionary<(double, double, int), string> Layers(UglyToad.PdfPig.Content.Page page)
    {
        var made = new Dictionary<(double, double, int), string>();
        try
        {
            foreach (var (name, contents) in page.GetOptionalContents())
                foreach (var path in contents.SelectMany(c => c.MarkedContent.Paths))
                    if (!string.IsNullOrWhiteSpace(name)) made.TryAdd(Key(path), name.Trim());
        }
        // Without them everything comes in on one layer.
        catch (Exception exception) when (exception is not OutOfMemoryException) { made.Clear(); }
        return made;
    }

    private static (double, double, int) Key(PdfPath path)
    {
        var box = path.GetBoundingRectangle();
        return box is null ? (0, 0, 0) : (Math.Round(box.Value.Left, 3), Math.Round(box.Value.Bottom, 3), HashCode.Combine(Math.Round(box.Value.Right, 3), Math.Round(box.Value.Top, 3)));
    }

    private static Pt At(PdfPoint p) => new(p.X * Millimetres, p.Y * Millimetres);

    private static IEnumerable<Entity> Shapes(PdfPath path)
    {
        foreach (var part in path)
        {
            var run = new List<Pt>();
            var closed = false;
            var made = new List<Entity>();
            void End()
            {
                if (run.Count > 1) made.AddRange(Run(run, closed));
                run = [];
                closed = false;
            }
            foreach (var command in part.Commands)
                switch (command)
                {
                    case PdfSubpath.Move move:
                        End();
                        run.Add(At(move.Location));
                        break;
                    case PdfSubpath.Line line:
                        if (run.Count == 0) run.Add(At(line.From));
                        run.Add(At(line.To));
                        break;
                    case PdfSubpath.CubicBezierCurve curve:
                        var end = At(curve.EndPoint);
                        var bent = Bent(At(curve.StartPoint), At(curve.FirstControlPoint), At(curve.SecondControlPoint), end);
                        if (bent is ArcEntity arc)
                        {
                            End();
                            made.Add(arc);
                        }
                        else run.AddRange(((PolyEntity)bent).Vertices.Select(v => v.P).Skip(run.Count > 0 ? 1 : 0));
                        if (run.Count == 0) run.Add(end);
                        break;
                    case PdfSubpath.Close when run.Count > 0:
                        closed = made.Count == 0;
                        End();
                        break;
                }
            End();
            foreach (var entity in made) yield return entity;
        }
    }

    private static IEnumerable<Entity> Run(List<Pt> points, bool closed)
    {
        var kept = new List<Pt>();
        foreach (var p in points)
            if (kept.Count == 0 || kept[^1].DistanceTo(p) > 1e-4) kept.Add(p);
        if (kept.Count > 2 && kept[0].DistanceTo(kept[^1]) <= 1e-4) { closed = true; kept.RemoveAt(kept.Count - 1); }
        if (kept.Count < 2) return [];
        if (closed) return [new PolyEntity(kept.Select(p => new Vertex(p)).ToArray(), true)];
        return Parts(kept).Select(part => part.Arc is { } arc ? arc
            : part.Points.Count == 2 ? new LineEntity(part.Points[0], part.Points[1])
            : (Entity)new PolyEntity(part.Points.Select(p => new Vertex(p)).ToArray(), false));
    }

    // A door is often plotted in one go, its leaf and then its swing: the arcs in a run are taken out of it.
    private static IEnumerable<(ArcEntity? Arc, List<Pt> Points)> Parts(List<Pt> points)
    {
        const int fewest = 6;
        var plain = 0;
        for (var i = 0; i + fewest <= points.Count; i++)
        {
            if (Round(points.GetRange(i, fewest)) is not { } arc) continue;
            var count = fewest;
            while (i + count < points.Count && Round(points.GetRange(i, count + 1)) is { } longer) (arc, count) = (longer, count + 1);
            if (i > plain) yield return (null, points.GetRange(plain, i - plain + 1));
            yield return (arc, points.GetRange(i, count));
            plain = i + count - 1;
            i = plain - 1;
        }
        if (points.Count - plain > 1) yield return (null, points.GetRange(plain, points.Count - plain));
    }

    /// <summary>The arc a run of short strokes stands for, or null when it is not one.</summary>
    private static ArcEntity? Round(IReadOnlyList<Pt> points)
    {
        if (points.Count < 6 || Geo.Circle3(points[0], points[points.Count / 2], points[^1]) is not var (centre, radius, from, sweep)) return null;
        if (Math.Abs(sweep) is < 0.1 or > 6.2) return null;
        // On the circle, and turning by about as much at each step.
        var most = Enumerable.Range(1, points.Count - 1).Max(i => points[i].DistanceTo(points[i - 1]));
        if (most > radius * 0.5 || points.Any(p => Math.Abs(p.DistanceTo(centre) - radius) > Math.Max(0.02, radius * 0.01))) return null;
        return sweep > 0 ? new(centre, radius, from, sweep) : new ArcEntity(centre, radius, from + sweep, -sweep);
    }

    private static Entity Bent(Pt a, Pt b, Pt c, Pt d)
    {
        Pt On(double t)
        {
            var u = 1 - t;
            return a * (u * u * u) + b * (3 * u * u * t) + c * (3 * u * t * t) + d * (t * t * t);
        }
        var points = Enumerable.Range(0, 13).Select(i => On(i / 12.0)).ToList();
        return (Entity?)Round(points) ?? new PolyEntity(points.Select(p => new Vertex(p)).ToArray(), false);
    }

    // An arc is often plotted as many strokes, or as a few short curves, each starting where the last ended.
    private static void Join(Drawing drawing)
    {
        var made = new List<Entity>();
        var run = new List<Entity>();
        static Pt Start(Entity e) => e is LineEntity l ? l.A : ((ArcEntity)e).Center + Pt.Polar(((ArcEntity)e).From, ((ArcEntity)e).Radius);
        static Pt Stop(Entity e) => e is LineEntity l ? l.B : ((ArcEntity)e).Center + Pt.Polar(((ArcEntity)e).From + ((ArcEntity)e).Sweep, ((ArcEntity)e).Radius);
        void End()
        {
            var at = 0;
            foreach (var (arc, points) in run.Count < 5 ? [] : Parts([Start(run[0]), .. run.Select(Stop)]))
            {
                if (arc is null) made.AddRange(run.GetRange(at, points.Count - 1));
                else made.Add(arc with { Layer = run[0].Layer });
                at += points.Count - 1;
            }
            if (at == 0) made.AddRange(run);
            run.Clear();
        }
        foreach (var entity in drawing.Entities)
        {
            if (entity is ArcEntity next && made.Count > 0 && run.Count == 0 && made[^1] is ArcEntity last && last.Layer == next.Layer
                && last.Center.DistanceTo(next.Center) <= last.Radius * 0.02 && Math.Abs(last.Radius - next.Radius) <= last.Radius * 0.02 && last.Sweep + next.Sweep < Math.Tau - 0.1)
            {
                if (Stop(last).DistanceTo(Start(next)) <= 0.05) { made[^1] = last with { Sweep = last.Sweep + next.Sweep }; continue; }
                if (Stop(next).DistanceTo(Start(last)) <= 0.05) { made[^1] = last with { From = next.From, Sweep = last.Sweep + next.Sweep }; continue; }
            }
            if (entity is not LineEntity line) { End(); made.Add(entity); continue; }
            if (run.Count > 0 && (Stop(run[^1]).DistanceTo(line.A) > 1e-3 || run[0].Layer != line.Layer)) End();
            run.Add(line);
        }
        End();
        drawing.Entities.Clear();
        foreach (var entity in made) drawing.Add(entity);
    }
}
