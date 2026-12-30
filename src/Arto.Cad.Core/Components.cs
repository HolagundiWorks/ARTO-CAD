using System.Globalization;

namespace Arto.Cad;

/// <summary>
/// The doors and windows offered as building components, in place of loose blocks. Each kind comes in the sizes it is
/// made in: whole millimetres in a metric project and whole inches in an imperial one, 25 mm standing for an inch.
/// </summary>
public static class Components
{
    public static readonly IReadOnlyList<(string Group, string Kind, double[] Inches)> Kinds =
    [
        (Standards.Door, "Swing", [24, 28, 30, 32, 36, 42]), (Standards.Door, "Double", [48, 56, 60, 64, 72]),
        (Standards.Door, "Sliding", [24, 28, 30, 32, 36, 60, 72]), (Standards.Door, "Folding", [24, 30, 32, 36, 48, 60, 72]),
        (Standards.Door, "Pocket", [24, 28, 30, 32]), (Standards.Door, "Garage", [96, 108, 192]),
        (Standards.Window, "Fixed", [18, 24, 30, 36, 42, 48, 54, 60]), (Standards.Window, "Casement", [18, 24, 30, 36, 42, 48, 54, 60]),
        (Standards.Window, "Sliding", [36, 42, 48, 54, 60, 72]), (Standards.Window, "Ventilator", [18, 24, 36])
    ];

    /// <summary>A trade size in millimetres: 12 is 300 mm in a metric project and a true 12" in an imperial one.</summary>
    public static double Trade(double inches, bool imperial) => inches * (imperial ? 25.4 : 25);

    /// <summary>The widths a kind is made in, in millimetres.</summary>
    public static IReadOnlyList<double> Widths(string group, string kind, bool imperial) =>
        Kinds.First(k => k.Group == group && k.Kind == kind).Inches.Select(i => Trade(i, imperial)).ToArray();

    /// <summary>
    /// The project's type of a kind and width, made with the usual heights when it has none. What it makes is listed
    /// with the project's types. The width is in millimetres.
    /// </summary>
    public static ComponentType Type(Drawing drawing, string group, string kind, double width)
    {
        var types = Standards.All(drawing, group);
        if (types.FirstOrDefault(t => t.Kind == kind && Math.Abs(t.Width - width) <= 2) is { } known) return known;
        var letter = group == Standards.Door ? "D" : kind == "Ventilator" ? "V" : "W";
        // Codes already on openings of another size are left to them.
        var used = types.Select(t => t.Code).Concat(drawing.Entities.OfType<InsertEntity>().Select(i => i.Code)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var n = 1;
        while (used.Contains(letter + n.ToString(CultureInfo.InvariantCulture))) n++;
        var lintel = Standards.Height(drawing, "lintel");
        var sill = group == Standards.Door ? 0 : kind == "Ventilator" ? lintel : Standards.Height(drawing, "sill");
        var height = group == Standards.Door ? lintel : kind == "Ventilator" ? Trade(18, drawing.Imperial) : Math.Max(Trade(12, drawing.Imperial), lintel - sill);
        var made = new ComponentType(letter + n.ToString(CultureInfo.InvariantCulture), kind, Math.Round(width, 1), height, sill);
        Standards.Set(drawing, group, made);
        return made;
    }

    /// <summary>A size found in a drawing, brought to the whole size it was meant as: 5 mm, or half an inch.</summary>
    public static double Meant(double width, bool imperial) => imperial ? Math.Round(width / 12.7) * 12.7 : Math.Round(width / 5) * 5;

    /// <summary>
    /// Puts the project's own doors and windows where openings were found, in place of the lines or blocks they were
    /// drawn with. Returns how many were made.
    /// </summary>
    public static int Replace(Drawing drawing, IEnumerable<FoundOpening> openings, bool imperial)
    {
        var made = 0;
        foreach (var opening in openings)
        {
            var old = opening.Ids.Select(drawing.Find).OfType<Entity>().ToList();
            if (old.Count == 0) continue;
            var group = opening.Window ? Standards.Window : Standards.Door;
            var type = Type(drawing, group, opening.Kind, Meant(opening.Width * drawing.MetresPerUnit * 1000, imperial));
            Placing.Use(drawing, group, type.Code);
            drawing.Remove(opening.Ids);
            drawing.Add(new InsertEntity(Placing.Block(drawing, group, type, opening.Thickness), opening.Middle,
                opening.FlipX ? -1 : 1, opening.FlipY ? -1 : 1, opening.Along.Angle)
            {
                Layer = opening.Window ? "A-GLAZ" : "A-DOOR", Code = type.Code, Level = old[0].Level,
                Source = old[0].Source.Length > 0 ? old[0].Source : old[0].Layer
            });
            made++;
        }
        return made;
    }

    /// <summary>Whether a library symbol is a door or window in plan, which is drawn as a component and not as a block.</summary>
    public static bool Replaces(string symbol) => Library.Group(symbol) == "DOOR"
        || Library.Group(symbol) == "WIND" && !symbol.StartsWith("WIND-Elevation", StringComparison.Ordinal) && !symbol.StartsWith("WIND-Detail", StringComparison.Ordinal);

    /// <summary>A small picture of a kind, as a PNG.</summary>
    public static byte[] Preview(string group, string kind, int side)
    {
        var drawing = Drawing.New();
        var name = group == Standards.Door ? Walls.Door(drawing, 900, 230, kind == "Swing" ? "" : kind) : Walls.Window(drawing, 900, 230, kind == "Fixed" ? "" : kind);
        foreach (var part in drawing.Blocks[name].Entities) drawing.Add(part with { Id = 0 });
        // The ends of the wall it stands in.
        foreach (var x in new[] { -1, 1 })
            drawing.Add(new PolyEntity([new(new(x * 450, -115)), new(new(x * 650, -115)), new(new(x * 650, 115)), new(new(x * 450, 115))], true));
        return Library.Picture(drawing, side);
    }
}
