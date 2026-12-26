using System.Globalization;

namespace Arto.Cad;

/// <summary>A wall's make-up. The finish is on both faces; sizes are in millimetres.</summary>
public sealed record WallType(string Code, string Material, double Core, double Finish, double Height, string Spec = "");

public static class WallTypes
{
    private const string Key = "walltype.";
    // Imperial walls are built to inch sizes: a 9" wall is 228.6, not 230.
    private static readonly WallType[] ImperialUsual =
    [
        new("WT1", "Brick", 228.6, 0, 3048),
        new("WT2", "Brick", 114.3, 0, 3048),
        new("WT3", "Brick, plastered", 228.6, 12.7, 3048),
        new("WT4", "RCC", 152.4, 0, 3048),
        new("WT5", "Block", 203.2, 12.7, 3048),
        new("PW", "Parapet", 114.3, 12.7, 1066.8),
        new("CW", "Compound wall", 228.6, 12.7, 1828.8)
    ];

    private static readonly WallType[] Usual =
    [
        new("WT1", "Brick", 230, 0, 3000),
        new("WT2", "Brick", 115, 0, 3000),
        new("WT3", "Brick, plastered", 230, 12, 3000),
        new("WT4", "RCC", 150, 0, 3000),
        new("WT5", "Block", 200, 12, 3000),
        new("PW", "Parapet", 115, 12, 1000),
        new("CW", "Compound wall", 230, 12, 1800)
    ];

    public static IReadOnlyList<WallType> All(Drawing drawing)
    {
        var types = (drawing.Imperial ? ImperialUsual : Usual).ToDictionary(t => t.Code, StringComparer.OrdinalIgnoreCase);
        foreach (var (key, value) in drawing.Info)
            if (key.StartsWith(Key, StringComparison.Ordinal) && value.Split('|') is [var material, var core, var finish, var height, .. var spec])
                types[key[Key.Length..]] = new(key[Key.Length..], material, Number(core), Number(finish), Number(height), spec.Length > 0 ? spec[0] : "");
        return types.Values.OrderBy(t => t.Code, StringComparer.OrdinalIgnoreCase).ToList();

        static double Number(string text) => double.TryParse(text, CultureInfo.InvariantCulture, out var value) ? value : 0;
    }

    public static void Set(Drawing drawing, WallType type)
    {
        drawing.Info[Key + type.Code.ToUpperInvariant()] = string.Create(CultureInfo.InvariantCulture,
            $"{type.Material.Replace('|', ' ')}|{type.Core}|{type.Finish}|{type.Height}|{(type.Spec ?? "").Replace('|', ' ')}");
        drawing.Changed();
    }
}

/// <summary>
/// A wall held as one object: its centre line, its core and the finish on each face. Faces, joins with other walls and
/// the gaps at doors and windows are worked out as it is drawn, so they follow every change.
/// </summary>
public sealed record WallEntity(IReadOnlyList<Pt> Path, bool Closed, double Core, double Finish, string Type) : Entity, IComposite
{
    public double Thickness => Core + 2 * Finish;
    public override string Kind => "WALL";
    public double Length => Stretches().Sum(s => s.Length);

    public IEnumerable<Seg> Stretches() =>
        Enumerable.Range(0, Path.Count - (Closed ? 0 : 1)).Select(i => new Seg(Path[i], Path[(i + 1) % Path.Count])).Where(s => s.Length > Geo.Eps);

    // The solid rectangles of the wall, to join other walls to.
    private IEnumerable<Pt[]> Bodies() => Stretches().Select(s =>
    {
        var side = (s.B - s.A).Unit.Left * (Thickness / 2);
        return (Pt[])[s.A + side, s.B + side, s.B - side, s.A - side];
    });

    /// <summary>The doors and windows standing in this wall: the middle, direction and width of each.</summary>
    public IEnumerable<(InsertEntity Opening, Pt Middle, Pt Along, double Width)> Openings(Drawing drawing)
    {
        foreach (var insert in drawing.Entities.OfType<InsertEntity>())
        {
            if (Arto.Cad.Openings.Letter(insert.Block) is null || insert.Level != Level && Level.Length > 0) continue;
            var turn = Pt.Polar(insert.Rotation, 1);
            foreach (var stretch in Stretches())
            {
                var along = (stretch.B - stretch.A).Unit;
                if (Math.Abs(Pt.Cross(along, turn)) > 0.02 || stretch.DistanceTo(insert.At) > Thickness / 2 + Geo.Eps) continue;
                var spread = insert.Curves(drawing).SelectMany(c => Geo.Flatten([c])).Select(p => Pt.Dot(p - insert.At, along)).ToList();
                if (spread.Count == 0) break;
                double low = spread.Min(), high = spread.Max();
                yield return (insert, stretch.A + along * (Pt.Dot(insert.At - stretch.A, along) + (low + high) / 2), along, high - low);
                break;
            }
        }
    }

    /// <summary>Gives the wall a new make-up, and remakes its doors and windows to the new thickness.</summary>
    public void Remake(Drawing drawing, double core, double finish, string type)
    {
        var standing = Openings(drawing).ToList();
        drawing.Replace(this with { Core = core, Finish = finish, Type = type });
        foreach (var (opening, _, _, width) in standing)
        {
            var thick = core + 2 * finish;
            var block = opening.Block.Split('_') switch
            {
                ["DOOR", _, _, .. var rest] => Walls.Door(drawing, width, thick, rest.Length > 0 ? Title(rest[0]) : ""),
                ["WINDOW", _, _, .. var rest] => Walls.Window(drawing, width, thick, rest.Length > 0 ? Title(rest[0]) : ""),
                _ => opening.Block
            };
            drawing.Replace(opening with { Block = block });
        }
    }

    private static string Title(string word) => word[..1] + word[1..].ToLowerInvariant();

    /// <summary>The face lines, joined to other walls; with <paramref name="cut"/> they stop at doors and windows.</summary>
    public IReadOnlyList<(Seg Line, bool Outer)> Faces(Drawing drawing, bool cut = true)
    {
        var others = drawing.Entities.OfType<WallEntity>().Where(w => w.Id != Id && w.Level == Level && !ReferenceEquals(w, this))
            .SelectMany(w => w.Bodies()).ToList();
        var holes = !cut ? [] : Openings(drawing).Select(o =>
        {
            var (end, side) = (o.Along * (o.Width / 2), o.Along.Left * (Thickness / 2 + Geo.Eps * 10));
            return (Middle: o.Middle, o.Along, o.Width, Box: (Pt[])[o.Middle - end + side, o.Middle + end + side, o.Middle + end - side, o.Middle - end - side]);
        }).ToList();

        var made = new List<(Seg, bool)>();
        void Add(double offset, bool outer)
        {
            foreach (var line in Walls.Lines(Path, Closed, offset, offset))
                made.AddRange(others.Concat(holes.Select(h => h.Box))
                    .Aggregate(new List<Seg> { new(line.A, line.B) }, (kept, body) =>
                        kept.SelectMany(k => Walls.Pieces(k, body)).Where(p => !Walls.Within(body, p.At(0.5))).ToList())
                    .Where(p => p.Length > Geo.Eps).Select(p => (p, outer)));
        }
        Add(Thickness / 2, true);
        if (Finish > 0) Add(Core / 2, false);
        // The jambs that close each opening.
        foreach (var hole in holes)
            foreach (var at in new[] { -hole.Width / 2, hole.Width / 2 })
            {
                var (middle, side) = (hole.Middle + hole.Along * at, hole.Along.Left * (Thickness / 2));
                made.Add((new Seg(middle - side, middle + side), true));
            }
        return made;
    }

    private IReadOnlyList<(Seg Line, bool Outer)> Drawn(Drawing drawing)
    {
        if (!drawing.WallLines.TryGetValue(this, out var lines)) drawing.WallLines[this] = lines = Faces(drawing);
        return lines;
    }

    public IEnumerable<Entity> Parts(Drawing drawing) => Drawn(drawing).Select(f =>
        (Entity)new LineEntity(f.Line.A, f.Line.B) { Layer = Finish > 0 && f.Outer ? "A-WALL-FNSH" : Layer });

    public override IEnumerable<Curve> Curves(Drawing drawing) => Drawn(drawing).Select(f => (Curve)f.Line);

    public override Entity Apply(Xf xf) => this with { Path = Path.Select(xf.Apply).ToArray(), Core = Core * xf.Factor, Finish = Finish * xf.Factor };

    public override Entity Stretch(Func<Pt, bool> inside, Pt by) => this with { Path = Path.Select(p => inside(p) ? p + by : p).ToArray() };
}
