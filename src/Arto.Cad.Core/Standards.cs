using System.Globalization;

namespace Arto.Cad;

/// <summary>
/// A predefined component. Sizes are in millimetres: <see cref="Height"/> is the height of a door or window and the
/// depth of a column or beam.
/// </summary>
public sealed record ComponentType(string Code, string Kind, double Width, double Height, double Sill = 0, string Spec = "");

/// <summary>
/// The sizes and specifications a project is built to, shared with the other ARTO applications. A group that the project
/// has not defined offers the usual sizes.
/// </summary>
public static class Standards
{
    public const string Door = "door", Window = "window", Column = "column", Beam = "beam";
    public static readonly string[] Groups = [Door, Window, Column, Beam];
    public static readonly string[] DoorKinds = ["Swing", "Double", "Sliding", "Folding"];
    public static readonly string[] WindowKinds = ["Fixed", "Sliding", "Casement", "Ventilator"];
    /// <summary>Heights and depths the project keeps, with their usual values.</summary>
    public static readonly (string Key, string Label, double Usual)[] Levels =
        [("lintel", "Lintel height", 2100), ("sill", "Sill height", 900), ("beam", "Beam depth", 450), ("slab", "Slab thickness", 150)];

    private static readonly Dictionary<string, ComponentType[]> Usual = new()
    {
        [Door] = [new("D1", "Swing", 900, 2100), new("D2", "Swing", 750, 2100), new("D3", "Double", 1500, 2100), new("D4", "Sliding", 1800, 2100)],
        [Window] = [new("W1", "Sliding", 1200, 1200, 900), new("W2", "Casement", 900, 1200, 900), new("V1", "Ventilator", 600, 450, 2100)],
        [Column] = [new("C1", "", 230, 230), new("C2", "", 230, 300), new("C3", "", 230, 450)],
        [Beam] = [new("B1", "", 230, 450), new("B2", "", 230, 300)]
    };

    private static string Prefix(string group) => $"std.{group}.";

    /// <summary>The types the project has defined itself.</summary>
    public static IReadOnlyList<ComponentType> Defined(Drawing drawing, string group)
    {
        var made = new List<ComponentType>();
        foreach (var (key, value) in drawing.Info)
            if (key.StartsWith(Prefix(group), StringComparison.Ordinal) && value.Split('|') is [var kind, var width, var height, var sill, var spec])
                made.Add(new(key[Prefix(group).Length..], kind, Number(width), Number(height), Number(sill), spec));
        return made.OrderBy(t => t.Code, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static IReadOnlyList<ComponentType> All(Drawing drawing, string group) =>
        Defined(drawing, group) is { Count: > 0 } own ? own : Usual[group];

    public static ComponentType? Find(Drawing drawing, string group, string code) =>
        All(drawing, group).FirstOrDefault(t => t.Code.Equals(code, StringComparison.OrdinalIgnoreCase));

    /// <summary>Makes the types of a group the project's own, so that their codes are kept for them.</summary>
    public static void Define(Drawing drawing, string group, IReadOnlyList<ComponentType> types)
    {
        var first = Defined(drawing, group).Count == 0;
        foreach (var type in types) Check(group, type);
        if (types.GroupBy(t => t.Code, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1) is { } twice)
            throw new InvalidOperationException($"Two {group} types have the code {twice.Key}.");
        foreach (var key in drawing.Info.Keys.Where(k => k.StartsWith(Prefix(group), StringComparison.Ordinal)).ToArray()) drawing.Info.Remove(key);
        foreach (var t in types)
            drawing.Info[Prefix(group) + t.Code.ToUpperInvariant()] =
                string.Create(CultureInfo.InvariantCulture, $"{t.Kind}|{t.Width}|{t.Height}|{t.Sill}|{Plain(t.Spec)}");
        drawing.Changed();
        if (!first || group is not (Door or Window)) return;
        // Openings coded before the types were the project's own give up a code that now means another size.
        var prefix = group == Door ? "DOOR" : "WINDOW";
        foreach (var insert in drawing.Entities.OfType<InsertEntity>().Where(i => i.Block.StartsWith(prefix, StringComparison.Ordinal)).ToArray())
            if (types.FirstOrDefault(t => t.Code == insert.Code) is { } type && !Placing.Fits(drawing, type, insert))
                drawing.Replace(insert with { Code = "" });
    }

    /// <summary>Adds one type, or changes the one of its code.</summary>
    public static void Set(Drawing drawing, string group, ComponentType type) =>
        Define(drawing, group, [.. All(drawing, group).Where(t => !t.Code.Equals(type.Code, StringComparison.OrdinalIgnoreCase)), type]);

    private static void Check(string group, ComponentType type)
    {
        if (type.Code.Length is 0 or > 8 || !type.Code.All(c => char.IsLetterOrDigit(c) || c == '-'))
            throw new InvalidOperationException("A code is up to 8 letters and digits, such as D1.");
        if (!(type.Width > 0 && type.Height > 0 && type.Width <= 20000 && type.Height <= 20000 && type.Sill is >= 0 and <= 20000))
            throw new InvalidOperationException($"Give {type.Code} a width and height in millimetres.");
        var kinds = group == Door ? DoorKinds : group == Window ? WindowKinds : [""];
        if (!kinds.Contains(type.Kind)) throw new InvalidOperationException($"{type.Code} is one of {string.Join(", ", kinds)}.");
    }

    /// <summary>A height or depth in millimetres.</summary>
    public static double Height(Drawing drawing, string key) =>
        drawing.Info.TryGetValue("std.height." + key, out var value) ? Number(value) : Levels.First(l => l.Key == key).Usual;

    public static void SetHeight(Drawing drawing, string key, double value)
    {
        if (!Levels.Any(l => l.Key == key)) throw new InvalidOperationException($"Heights are {string.Join(", ", Levels.Select(l => l.Key))}.");
        if (!(value >= 0 && value <= 20000)) throw new InvalidOperationException("Give the size in millimetres.");
        drawing.Info["std.height." + key] = value.ToString(CultureInfo.InvariantCulture);
        drawing.Changed();
    }

    private static string Plain(string text) => new(text.Select(c => char.IsControl(c) || c == '|' ? ' ' : c).Take(120).ToArray());
    private static double Number(string text) => double.TryParse(text, CultureInfo.InvariantCulture, out var value) ? value : 0;
}
