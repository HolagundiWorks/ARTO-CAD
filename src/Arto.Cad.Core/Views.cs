namespace Arto.Cad;

/// <summary>A tab over the drawing: which layers it shows, and the layer it draws on.</summary>
public sealed record DisciplineTab(string Name, string Title, string Layer);

/// <summary>The discipline tabs. A tab only hides layers from view and plot; the drawing keeps everything.</summary>
public static class Disciplines
{
    public static readonly IReadOnlyList<DisciplineTab> Tabs =
    [
        new("All", "All layers", ""), new("Concept", "Concept", SketchLayer), new("Working", "Working drawing", "A-WALL"), new("Electrical", "Electrical", "E-LITE"),
        new("Plumbing", "Plumbing", "P-PIPE"), new("Structural", "Structural", "S-BEAM"), new("Site", "Site plan", "L-SITE")
    ];

    /// <summary>Rough design sketches. What is drawn on the Concept tab stays on it, apart from the working drawings.</summary>
    public const string SketchLayer = "SK-CONC";
    public static bool Sketch(string layer) => layer.StartsWith("SK-", StringComparison.OrdinalIgnoreCase);

    /// <summary>The tab whose own work a layer is; the others only read it as background. P-FIXT is plumbing's.</summary>
    public static string Owner(string layer) => layer.Split('-')[0].ToUpperInvariant() switch
    {
        "SK" => "Concept",
        "E" or "M" => "Electrical",
        "P" => "Plumbing",
        "S" => "Structural",
        "L" or "C" => "Site",
        _ => "Working"
    };

    // What a services drawing is read against.
    private static readonly string[] Background =
        ["0", "A-WALL", "A-DOOR", "A-GLAZ", "A-COLS", "S-COLS", "A-GRID", "A-GRID-IDEN", "A-ROOM", "A-STRS", "A-LIFT",
            "A-ANNO-TEXT", "A-ANNO-TTLB", "A-LEVL", "X-REF"];
    private static readonly string[] Site =
        ["0", "A-WALL", "A-ROOF", "A-GRID", "A-GRID-IDEN", "A-ANNO-TEXT", "A-ANNO-DIMS", "A-ANNO-TTLB", "A-LEVL", "X-REF"];

    // What the frame is read against.
    private static readonly string[] Frame =
        ["0", "A-WALL", "A-COLS", "A-GRID", "A-GRID-IDEN", "A-ANNO-TEXT", "A-ANNO-DIMS", "A-ANNO-TTLB", "A-LEVL", "X-REF"];

    public static bool Shows(string tab, string layer)
    {
        bool In(string[] names) => names.Contains(layer, StringComparer.OrdinalIgnoreCase);
        bool Starts(string prefix) => layer.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        return tab switch
        {
            // Layers from elsewhere that are not a services or site layer are part of the working drawing.
            // With the sanitary fittings, which a working drawing is read with.
            "Concept" => In(["0", "A-LEVL"]) || Sketch(layer),
            "Working" => In(["P-FIXT"]) || !Starts("E-") && !Starts("P-") && !Starts("M-") && !Starts("L-") && !Starts("C-") && !Sketch(layer),
            "Electrical" => In(Background) || Starts("E-") || Starts("M-"),
            "Plumbing" => In(Background) || Starts("P-"),
            "Structural" => In(Frame) || Starts("S-"),
            "Site" => In(Site) || Starts("L-") || Starts("C-"),
            _ => true
        };
    }

    /// <summary>Whether a tab offers the blocks of a library group, such as PLMB.</summary>
    public static bool Offers(string tab, string group) => tab switch
    {
        "Working" => group is "DOOR" or "WIND" or "FURN" or "INTR" or "PLMB" or "PEOP" or "ELVN",
        "Concept" => group is "FURN" or "PEOP" or "TREE" or "VEHC",
        "Electrical" => group is "ELEC" or "HVAC",
        "Plumbing" => group is "PLMB",
        // The frame is drawn, not placed.
        "Structural" => false,
        "Site" => group is "TREE" or "PALM" or "SHRB" or "PERN" or "LAND" or "VEHC",
        _ => true
    };

    // The layers a discipline draws on, listed when its tab is opened.
    private static readonly Dictionary<string, string[]> Own = new()
    {
        ["Concept"] = [SketchLayer], ["Working"] = ["A-WALL", "A-DOOR", "A-GLAZ", "A-FURN", "A-ANNO-TEXT", "A-ANNO-DIMS"],
        ["Electrical"] = ["E-LITE", "E-POWR"], ["Plumbing"] = ["P-FIXT", "P-PIPE"],
        ["Structural"] = ["S-COLS", "S-BEAM", "S-FOOT", "S-LINT"], ["Site"] = ["L-SITE", "C-PROP"]
    };

    public static void Open(Drawing drawing, DisciplineTab tab)
    {
        drawing.Tab = tab.Name;
        if (tab.Layer.Length == 0)
        {
            // The sketch layer is left behind with its tab, or the next line drawn would be a sketch.
            if (Sketch(drawing.CurrentLayer)) drawing.CurrentLayer = "0";
            return;
        }
        // Looking at a tab is not a change to be saved.
        foreach (var name in Own[tab.Name])
            if (drawing.Layers.All(l => !l.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                drawing.Layers.Add(LayerMap.Standard.First(l => l.Name == name));
        drawing.CurrentLayer = tab.Layer;
    }
}

/// <summary>A level as entered: its earlier name when it is being renamed, its name and its height.</summary>
public sealed record LevelEntry(string? Was, string Name, double Elevation);

/// <summary>
/// The floors, sections and elevations of a project, each drawn in a space of its own. A name with Section or Elevation
/// in it is a view; the others are floors, whose lines are drawn across every view.
/// </summary>
public static class Levels
{
    public const string Layer = "A-LEVL";

    public static bool IsView(string name) =>
        name.Contains("Section", StringComparison.OrdinalIgnoreCase) || name.Contains("Elevation", StringComparison.OrdinalIgnoreCase);

    private static bool Same(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);

    public static void Check(string name)
    {
        if (name.Length is 0 or > 24 || name.Any(c => char.IsWhiteSpace(c) || c == '|') || name == "*" || Same(name, "Off"))
            throw new InvalidOperationException("A level name is one word of up to 24 characters.");
    }

    public static void Add(Drawing drawing, string name, double elevation)
    {
        Check(name);
        if (drawing.Levels.Any(l => Same(l.Name, name))) throw new InvalidOperationException($"There is a level {name} already.");
        // The first level takes what is drawn so far; the grid belongs to every floor.
        if (drawing.Levels.Count == 0)
            foreach (var entity in drawing.Entities.ToArray())
                drawing.Replace(entity with { Level = entity.Layer.Contains("GRID", StringComparison.OrdinalIgnoreCase) ? Drawing.EveryLevel : name });
        drawing.Levels.Add(new(name, elevation));
        if (drawing.CurrentLevel.Length == 0) drawing.CurrentLevel = name;
    }

    /// <summary>Makes the levels those listed. A level with objects on it cannot be left out.</summary>
    public static void Define(Drawing drawing, IReadOnlyList<LevelEntry> entries)
    {
        foreach (var entry in entries) Check(entry.Name);
        if (entries.GroupBy(e => e.Name, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1) is { } twice)
            throw new InvalidOperationException($"Two levels are named {twice.Key}.");
        var kept = entries.Where(e => e.Was is not null).ToDictionary(e => e.Was!, e => e, StringComparer.OrdinalIgnoreCase);
        foreach (var level in drawing.Levels.Where(l => !kept.ContainsKey(l.Name)))
            if (drawing.Entities.Any(e => Same(e.Level, level.Name) && !Same(e.Layer, Layer)))
                throw new InvalidOperationException($"{level.Name} has objects on it. Erase them first.");
        drawing.Entities.RemoveAll(e => Same(e.Layer, Layer));

        // All renames at once, so that two levels can exchange names.
        string Renamed(string name) => kept.TryGetValue(name, out var to) ? to.Name : name;
        foreach (var entity in drawing.Entities.Where(e => kept.ContainsKey(e.Level)).ToArray())
            drawing.Replace(entity with { Level = Renamed(entity.Level) });
        var current = Renamed(drawing.CurrentLevel);
        var traced = Renamed(drawing.TraceLevel);
        drawing.Levels.Clear();
        drawing.CurrentLevel = "";
        foreach (var entry in entries)
            if (entry.Was is null) Add(drawing, entry.Name, entry.Elevation);
            else drawing.Levels.Add(new(entry.Name, entry.Elevation));
        drawing.CurrentLevel = drawing.Levels.FirstOrDefault(l => Same(l.Name, current))?.Name ?? drawing.Levels.FirstOrDefault()?.Name ?? "";
        drawing.TraceLevel = drawing.Levels.Any(l => Same(l.Name, traced)) ? traced : "";
        Annotate(drawing);
    }

    /// <summary>Draws the line of every floor, with its name and height, in each section and elevation.</summary>
    public static void Annotate(Drawing drawing)
    {
        drawing.Entities.RemoveAll(e => Same(e.Layer, Layer));
        var floors = drawing.Levels.Where(l => !IsView(l.Name)).ToList();
        var views = drawing.Levels.Where(l => IsView(l.Name)).ToList();
        if (floors.Count > 0 && views.Count > 0)
        {
            drawing.SetLayer(drawing.Layers.FirstOrDefault(l => Same(l.Name, Layer)) ?? LayerMap.Standard.First(l => l.Name == Layer));
            var measured = drawing.Entities.Where(e => !IsView(e.Level) && e is not XLineEntity).ToList();
            if (measured.Count == 0) measured = drawing.Entities.Where(e => e is not XLineEntity && !Same(e.Layer, Layer)).ToList();
            var plan = measured.SelectMany(e => e.Curves(drawing)).SelectMany(c => Geo.Flatten([c])).ToList();
            var metre = 1 / drawing.MetresPerUnit;
            var (left, right) = plan.Count > 0 ? (plan.Min(p => p.X), plan.Max(p => p.X)) : (0, 15 * metre);
            var h = drawing.TextHeight;
            (left, right) = (left - 4 * h, Math.Max(right, left + 10 * h) + 4 * h);
            foreach (var view in views)
                foreach (var floor in floors)
                {
                    var y = floor.Elevation;
                    var mark = new Pt(right + h, y);
                    drawing.Add(new LineEntity(new(left, y), new(right + h * 14, y)) { Layer = Layer, Level = view.Name });
                    drawing.Add(new PolyEntity([new(mark), new(mark + new Pt(-h / 2, h * 0.75)), new(mark + new Pt(h / 2, h * 0.75))], true)
                        { Layer = Layer, Level = view.Name });
                    drawing.Add(new TextEntity(new(right + h * 2, y + h * 0.5), h, 0,
                        $"{floor.Name} {Commands.Elevation(drawing, y)}") { Layer = Layer, Level = view.Name });
                }
        }
        drawing.Changed();
    }
}

public static partial class Commands
{
    private static IEnumerable<Prompt> TraceDiscipline(Session s)
    {
        var which = new Prompt(Ask.Word, "Discipline to show faded underneath", ["Off", .. Disciplines.Tabs.Select(t => t.Name)]);
        yield return which;
        if (!which.Entered) s.Drawing.TraceTab = which.Keyword == "Off" ? "" : which.Keyword;
    }

    private static IEnumerable<Prompt> Tab(Session s)
    {
        var which = new Prompt(Ask.Word, "Tab to show", [.. Disciplines.Tabs.Select(t => t.Name)]);
        yield return which;
        if (which.Entered) yield break;
        var kind = DrawingSet.KindOfTab(which.Keyword);
        if (DrawingSet.Is(s.Drawing) && which.Keyword != "All" && kind != DrawingSet.Get(s.Drawing, DrawingSet.KindKey))
        {
            var floor = DrawingSet.Get(s.Drawing, DrawingSet.FloorKey);
            if (Arto.Cad.Levels.IsView(floor)) floor = DrawingSet.LowestFloor(s.Drawing);
            s.Request("DRAWING", $"{kind} {floor}");
            yield break;
        }
        Disciplines.Open(s.Drawing, Disciplines.Tabs.First(t => t.Name == which.Keyword));
        s.Selection.Clear();
    }
}
