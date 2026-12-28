namespace Arto.Cad;

/// <summary>
/// Puts the layers of a drawing from elsewhere onto the standard set. Only an object's layer changes, the name it came
/// from is kept on it, and nothing moves until the user says so.
/// </summary>
public static class LayerMap
{
    public static readonly IReadOnlyList<Layer> Standard =
    [
        new("0", 7), new("A-WALL", 7), new("A-DOOR", 2), new("A-GLAZ", 4), new("A-COLS", 1), new("A-FLOR", 8),
        new("A-FURN", 6), new("A-ANNO-TEXT", 3), new("A-ANNO-DIMS", 5), new("A-ANNO-PATT", 9),
        new("A-GRID", 8, LineType: "CENTER"), new("A-GRID-IDEN", 8), new("A-STRS", 2), new("A-ROOF", 1), new("A-CLNG", 3), new("A-ROOM", 3),
        new("A-ELEV", 4), new("A-SECT", 1), new("A-LIFT", 2), new("A-DEMO", 1, LineType: "DASHED"), new("A-EXIST", 8),
        new("A-ANNO-TTLB", 7), new("S-COLS", 1), new("S-BEAM", 30, LineType: "HIDDEN"), new("S-LINT", 30, LineType: "DASHED"), new("S-FOOT", 30),
        new("E-LITE", 6), new("E-POWR", 2), new("P-FIXT", 6), new("P-PIPE", 4), new("M-HVAC", 140),
        new("A-LEVL", 8, LineType: "CENTER"), new("L-SITE", 3), new("C-PROP", 1, LineType: "PHANTOM"),
        new("SK-CONC", 8), new("A-ANNO-SYMB", 7), new("A-ANNO-SECT", 7, LineType: "CENTER"), new("A-ANNO-NOTE", 1, LineType: "DASHED")
    ];

    // The first rule that fits wins, so writing and hatching are known before what they are written on.
    private static readonly (string[] Words, string Layer)[] Rules =
    [
        (["HATCH", "PATT"], "A-ANNO-PATT"), (["DIM"], "A-ANNO-DIMS"), (["TEXT", "TXT", "NOTE", "LABEL"], "A-ANNO-TEXT"),
        (["TITLE", "BORDER", "TTLB", "TBLK"], "A-ANNO-TTLB"), (["ELEV"], "A-ELEV"), (["SECT"], "A-SECT"),
        (["GRID", "CENTRE", "CENTER", "AXIS"], "A-GRID"), (["STAIR", "STRS"], "A-STRS"), (["LIFT", "ELEVATOR"], "A-LIFT"),
        (["DEMO"], "A-DEMO"), (["EXIST"], "A-EXIST"), (["BEAM"], "S-BEAM"), (["LINTEL", "LINT"], "S-LINT"), (["FOOT", "FOUND", "PLINTH"], "S-FOOT"),
        (["COLUMN", "COLS"], "A-COLS"), (["DOOR"], "A-DOOR"), (["WINDOW", "GLAZ", "WIN"], "A-GLAZ"), (["WALL"], "A-WALL"),
        (["ROOF"], "A-ROOF"), (["CEIL", "CLNG"], "A-CLNG"), (["ROOM", "AREA"], "A-ROOM"), (["FURN"], "A-FURN"),
        (["FLOOR", "FLOR", "SLAB", "TILE"], "A-FLOR"), (["LIGHT", "LITE"], "E-LITE"), (["ELEC", "POWER", "SWITCH", "SOCKET"], "E-POWR"),
        (["SANIT", "FIXT", "WC", "BASIN"], "P-FIXT"), (["PLUMB", "PIPE", "DRAIN", "WATER"], "P-PIPE"), (["HVAC", "DUCT"], "M-HVAC"),
        (["SITE", "LAND", "TREE", "ROAD"], "L-SITE"), (["PROPERTY", "BOUNDARY", "SETBACK"], "C-PROP")
    ];

    public static bool IsStandard(string name) => Standard.Any(l => l.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    /// <summary>The standard layer the words in a name point to, or null.</summary>
    public static string? Suggest(string name)
    {
        var words = name.ToUpperInvariant().Split(['-', '_', ' ', '.', '$', '|'], StringSplitOptions.RemoveEmptyEntries);
        // A word starts with the keyword, so that WALLS and FURNITURE fit and a short one inside another word does not.
        return Rules.FirstOrDefault(r => r.Words.Any(k => words.Any(w => k.Length <= 3 ? w == k || w == k + "S" : w.StartsWith(k, StringComparison.Ordinal)))).Layer;
    }

    /// <summary>Layers with objects that are not in the standard set, with how many objects and where they would go.</summary>
    public static IReadOnlyList<(string Name, int Objects, string? Suggested)> Foreign(Drawing drawing) => drawing.Entities
        .GroupBy(e => e.Layer, StringComparer.OrdinalIgnoreCase)
        .Where(g => !IsStandard(g.Key) && !g.Key.Equals(References.Layer, StringComparison.OrdinalIgnoreCase))
        .Select(g => (g.Key, g.Count(), Suggest(g.Key)))
        .OrderBy(x => x.Key, StringComparer.OrdinalIgnoreCase).ToList();

    /// <summary>
    /// Moves layers onto standard ones. Every source is read before anything moves, so two layers can change places.
    /// Objects on locked layers stay. A source left empty is removed.
    /// </summary>
    public static (int Moved, int Locked) Apply(Drawing drawing, IReadOnlyDictionary<string, string> map)
    {
        var to = new Dictionary<string, Layer>(StringComparer.OrdinalIgnoreCase);
        foreach (var (source, target) in map)
        {
            if (source == "0" || source.Equals("Defpoints", StringComparison.OrdinalIgnoreCase) || source.Contains('|'))
                throw new ArgumentException($"Layer {source} cannot be mapped.");
            if (!drawing.Layers.Any(l => l.Name.Equals(source, StringComparison.OrdinalIgnoreCase))) throw new ArgumentException($"No layer named {source}.");
            to[source] = Standard.FirstOrDefault(l => l.Name.Equals(target, StringComparison.OrdinalIgnoreCase))
                ?? throw new ArgumentException($"{target} is not a standard layer. LAYMAP ? lists them.");
        }
        var locked = drawing.Layers.Where(l => l.Locked).Select(l => l.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var (moved, held) = (0, 0);
        Entity Move(Entity e, bool count)
        {
            if (!to.TryGetValue(e.Layer, out var target) || target.Name.Equals(e.Layer, StringComparison.OrdinalIgnoreCase)) return e;
            if (locked.Contains(e.Layer)) { if (count) held++; return e; }
            if (count) moved++;
            return e with { Layer = target.Name, Source = e.Source.Length > 0 ? e.Source : e.Layer };
        }
        foreach (var target in to.Values)
            if (!drawing.Layers.Any(l => l.Name.Equals(target.Name, StringComparison.OrdinalIgnoreCase))) drawing.SetLayer(target);
        foreach (var entity in drawing.Entities.ToArray()) drawing.Replace(Move(entity, true));
        foreach (var (name, block) in drawing.Blocks.ToArray()) drawing.Blocks[name] = block with { Entities = block.Entities.Select(e => Move(e, false)).ToArray() };
        var used = drawing.Entities.Concat(drawing.Blocks.Values.SelectMany(b => b.Entities)).Select(e => e.Layer).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var source in to.Keys)
            if (!used.Contains(source) && !source.Equals(drawing.CurrentLayer, StringComparison.OrdinalIgnoreCase) && !locked.Contains(source) && !IsStandard(source))
                drawing.Layers.RemoveAll(l => l.Name.Equals(source, StringComparison.OrdinalIgnoreCase));
        drawing.Changed();
        return (moved, held);
    }
}
