using ACadSharp;
using ACadSharp.Entities;
using ACadSharp.IO;
using ACadSharp.Tables;

namespace Arto.Cad;

/// <summary>
/// Reads a DWG into a drawing. ARTO CAD never writes DWG. Model space is read; kinds it has no object for are counted.
/// </summary>
public static class DwgImport
{
    private const long MaxBytes = 128 * 1024 * 1024;

    public static DxfLoad Read(string path)
    {
        using var file = File.OpenRead(path);
        if (file.Length > MaxBytes) throw new InvalidDataException("The DWG is larger than 128 MiB.");
        try { return Convert(DwgReader.Read(file, null)); }
        // A damaged or unsupported file fails in many ways inside the reader.
        catch (Exception exception) when (exception is not (OutOfMemoryException or InvalidDataException))
        {
            throw new InvalidDataException($"This DWG cannot be read. {exception.Message}");
        }
    }

    public static DxfLoad Convert(CadDocument document)
    {
        var drawing = new Drawing
        {
            Units = document.Header.InsUnits.ToString() switch
            {
                "Inches" => "in", "Feet" => "ft", "Centimeters" => "cm", "Meters" => "m", _ => "mm"
            }
        };
        drawing.TextHeight = 0.2 / drawing.MetresPerUnit;
        foreach (var layer in document.Layers)
            drawing.SetLayer(new(layer.Name, Index(layer),
                layer.IsOn && !layer.Flags.HasFlag(LayerFlags.Frozen), layer.Flags.HasFlag(LayerFlags.Locked), LineTypes.Known(layer.LineType?.Name ?? ""),
                LineWeights.Known((int)layer.LineWeight / 100.0)));
        var skipped = 0;
        var objects = 0;
        foreach (var record in document.BlockRecords)
        {
            if (record.Name.StartsWith("*Model_Space", StringComparison.OrdinalIgnoreCase)
                || record.Name.StartsWith("*Paper_Space", StringComparison.OrdinalIgnoreCase)) continue;
            var list = new List<Entity>();
            foreach (var source in record.Entities)
                foreach (var entity in Map(source))
                    list.Add(entity with { Id = -list.Count - 1 });
            var basis = record.BlockEntity.BasePoint;
            drawing.Blocks[record.Name] = new(new(basis.X, basis.Y), list);
        }
        foreach (var source in document.Entities)
            foreach (var entity in Map(source))
                drawing.Add(entity);
        if (drawing.Layers.Count == 0) drawing.SetLayer(new("0", 7));
        var current = document.Header.CurrentLayerName;
        drawing.CurrentLayer = drawing.Layers.Any(l => l.Name == current) ? current : drawing.Layers[0].Name;
        return new(drawing, skipped);

        IEnumerable<Entity> Map(ACadSharp.Entities.Entity source)
        {
            if (++objects > 400_000) throw new InvalidDataException("The DWG has too many objects.");
            var layer = source.Layer?.Name ?? "0";
            static Pt P(CSMath.XYZ p) => new(p.X, p.Y);
            var made = new List<Entity>();
            var flipped = false;
            switch (source)
            {
                case Line line:
                    made.Add(new LineEntity(P(line.StartPoint), P(line.EndPoint)));
                    break;
                // An arc is also a circle to the library, so it comes first.
                case Arc arc when arc.Radius > 0:
                    var sweep = Geo.Positive(arc.EndAngle - arc.StartAngle);
                    made.Add(new ArcEntity(P(arc.Center), arc.Radius, arc.StartAngle, sweep == 0 ? Math.Tau : sweep));
                    flipped = arc.Normal.Z < 0;
                    break;
                case Circle circle when circle.Radius > 0:
                    made.Add(new CircleEntity(P(circle.Center), circle.Radius));
                    flipped = circle.Normal.Z < 0;
                    break;
                case LwPolyline light when light.Vertices.Count > 1:
                    made.Add(new PolyEntity(light.Vertices.Select(v => new Vertex(new(v.Location.X, v.Location.Y), v.Bulge)).ToArray(), light.IsClosed));
                    flipped = light.Normal.Z < 0;
                    break;
                case Polyline2D heavy when heavy.Vertices.Count() > 1:
                    made.Add(new PolyEntity(heavy.Vertices.Select(v => new Vertex(new(v.Location.X, v.Location.Y), v.Bulge)).ToArray(), heavy.IsClosed));
                    break;
                case Ellipse ellipse when ellipse.RadiusRatio > 0 && P(ellipse.MajorAxisEndPoint).Length > 0:
                    var run = Geo.Positive(ellipse.EndParameter - ellipse.StartParameter);
                    // Seen from below, the ellipse runs the other way; its centre and axis need no change.
                    var start = ellipse.Normal.Z < 0 && run != 0 ? -(ellipse.StartParameter + run) : ellipse.StartParameter;
                    made.Add(new EllipseEntity(P(ellipse.Center), P(ellipse.MajorAxisEndPoint), ellipse.RadiusRatio,
                        Geo.Positive(start), run == 0 ? Math.Tau : run));
                    break;
                case Spline spline when spline.TryPolygonalVertexes(128, out var curve) && curve.Count > 1:
                    made.Add(new PolyEntity(curve.Select(p => new Vertex(P(p))).ToArray(), false));
                    break;
                case ACadSharp.Entities.TextEntity text when text.Height > 0:
                    var centred = text.HorizontalAlignment is TextHorizontalAlignment.Center or TextHorizontalAlignment.Middle;
                    made.Add(new Arto.Cad.TextEntity(centred ? P(text.AlignmentPoint) : P(text.InsertPoint), text.Height, text.Rotation,
                        text.Value ?? "", centred ? 1 : 0));
                    break;
                case MText paragraph when paragraph.Height > 0:
                    var block = new MTextEntity(P(paragraph.InsertPoint), paragraph.Height, paragraph.Rotation,
                        Math.Max(paragraph.RectangleWidth, 0), (paragraph.PlainText ?? "").ReplaceLineEndings("\n"));
                    // Placed from whichever of the nine attachment points the drawing used.
                    var attached = Math.Clamp((int)paragraph.AttachmentPoint, 1, 9) - 1;
                    var (wide, tall) = block.Size();
                    var along = Pt.Polar(block.Rotation, 1);
                    made.Add(block with { At = block.At - along * (wide * (attached % 3) / 2) + along.Left * (tall * (attached / 3) / 2) });
                    break;
                case Insert insert when insert.Block is not null:
                    var name = insert.Block.Name;
                    var cos = Math.Cos(insert.Rotation);
                    var sin = Math.Sin(insert.Rotation);
                    var columns = Math.Clamp((int)insert.ColumnCount, 1, 100);
                    var rows = Math.Clamp((int)insert.RowCount, 1, 100);
                    for (var row = 0; row < rows; row++)
                        for (var column = 0; column < columns; column++)
                        {
                            double x = column * insert.ColumnSpacing, y = row * insert.RowSpacing;
                            made.Add(new InsertEntity(name, P(insert.InsertPoint) + new Pt(x * cos - y * sin, x * sin + y * cos),
                                insert.XScale, insert.YScale, insert.Rotation));
                        }
                    flipped = insert.Normal.Z < 0;
                    break;
                // A dimension comes through as the block that draws it.
                case Dimension dimension when dimension.Block is not null:
                    var basis = dimension.Block.BlockEntity.BasePoint;
                    made.Add(new InsertEntity(dimension.Block.Name, new(basis.X, basis.Y)));
                    break;
                case Hatch hatch:
                    // The outer outline only; holes in a hatch are filled.
                    var outline = hatch.Paths.Select(path => path.GetPoints(64).Select(P).ToList())
                        .Where(points => points.Count >= 3)
                        .MaxBy(points => (points.Max(p => p.X) - points.Min(p => p.X)) * (points.Max(p => p.Y) - points.Min(p => p.Y)));
                    if (outline is not null)
                        made.Add(new HatchEntity(outline, hatch.IsSolid ? "SOLID" : "ANSI31", drawing.TextHeight / 2, 0));
                    break;
            }
            if (made.Count == 0) skipped++;
            return made.Select(entity => (flipped ? entity.Apply(Xf.Mirror(default, new(0, 1))) : entity) with { Layer = layer }).ToList();
        }
    }

    private static int Index(ACadSharp.Tables.Layer layer) =>
        !layer.Color.IsTrueColor && layer.Color.Index is > 0 and < 256 ? layer.Color.Index : 7;
}
