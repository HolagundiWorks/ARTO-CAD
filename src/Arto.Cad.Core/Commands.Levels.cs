using System.Globalization;

namespace Arto.Cad;

public static partial class Commands
{
    private static IEnumerable<Prompt> Level(Session s)
    {
        var drawing = s.Drawing;
        var action = new Prompt(Ask.Word, "Level option", "New", "Set", "Copy", "Trace", "Elevation", "Delete", "?");
        yield return action;
        if (action.Entered) yield break;
        if (action.Keyword == "?")
        {
            if (drawing.Levels.Count == 0) s.Say("No levels yet: every object is on one floor. LEVEL New makes the first one.");
            foreach (var level in drawing.Levels.OrderByDescending(l => l.Elevation))
                s.Say($"{(Same(level.Name, drawing.CurrentLevel) ? "*" : " ")} {level.Name}  {drawing.Format(level.Elevation)}  " +
                    $"({drawing.Entities.Count(e => Same(e.Level, level.Name))} objects){(Same(level.Name, drawing.TraceLevel) ? "  traced" : "")}");
            yield break;
        }

        var name = new Prompt(Ask.Text, action.Keyword switch
        {
            "New" => "Name of the new level (one word)", "Copy" => "Copy this level's objects to level",
            "Trace" => "Level to show faded underneath, or Off", _ => "Level name"
        });
        yield return name;
        if (name.Entered) yield break;
        var set = DrawingSet.Is(drawing);
        var kind = DrawingSet.Get(drawing, DrawingSet.KindKey) is { Length: > 0 } held && held != DrawingSet.View && held != DrawingSet.Site
            ? held : DrawingSet.Architecture;
        if (set && action.Keyword == "Trace" && !Same(name.Text, "Off"))
        {
            s.Say("Each floor is its own file here. XREF Attach lays another floor's plan underneath.");
            yield break;
        }
        var found = drawing.Levels.FirstOrDefault(l => Same(l.Name, name.Text));
        if (action.Keyword == "New")
        {
            if (found is not null) throw new InvalidOperationException($"There is a level {found.Name} already.");
            Levels.Check(name.Text);
        }
        else if (action.Keyword == "Trace" && Same(name.Text, "Off"))
        {
            drawing.TraceLevel = "";
            drawing.Changed();
            yield break;
        }
        else if (found is null) throw new InvalidOperationException($"There is no level {name.Text}. LEVEL ? lists them.");

        switch (action.Keyword)
        {
            case "New":
            case "Elevation":
                var height = new Prompt(Ask.Text, $"Elevation of the floor <{drawing.Format(found?.Elevation ?? 0)}>");
                yield return height;
                var elevation = found?.Elevation ?? 0;
                if (!height.Entered)
                    elevation = s.ParseLength(height.Text) ?? throw new InvalidOperationException("The elevation is a number, such as 3000 or -2400.");
                if (action.Keyword == "Elevation") drawing.Levels[drawing.Levels.IndexOf(found!)] = found! with { Elevation = elevation };
                else
                {
                    Levels.Add(drawing, name.Text, elevation);
                    if (set)
                    {
                        Levels.Annotate(drawing);
                        drawing.Changed();
                        s.Request("DRAWING", $"{kind} {name.Text}");
                        break;
                    }
                    drawing.CurrentLevel = name.Text;
                    s.Selection.Clear();
                }
                Levels.Annotate(drawing);
                break;
            case "Set":
                if (set)
                {
                    s.Request("DRAWING", $"{kind} {found!.Name}");
                    yield break;
                }
                drawing.CurrentLevel = found!.Name;
                if (Same(drawing.TraceLevel, found.Name)) drawing.TraceLevel = "";
                s.Selection.Clear();
                break;
            case "Trace":
                if (Same(found!.Name, drawing.CurrentLevel)) throw new InvalidOperationException("That is the current level.");
                drawing.TraceLevel = found.Name;
                break;
            case "Copy":
                if (Same(found!.Name, drawing.CurrentLevel)) throw new InvalidOperationException("That is the current level.");
                if (set)
                {
                    s.Request("DRAWING", $"Copy {kind} {found.Name}");
                    yield break;
                }
                var copies = drawing.Entities.Where(e => Same(e.Level, drawing.CurrentLevel)).ToList();
                foreach (var entity in copies) drawing.Add(entity with { Level = found.Name });
                s.Say($"{copies.Count} objects copied to {found.Name}.");
                break;
            case "Delete":
                if (Same(found!.Name, drawing.CurrentLevel)) throw new InvalidOperationException("Set another level first.");
                if (drawing.Entities.Any(e => Same(e.Level, found.Name) && !Same(e.Layer, Levels.Layer)))
                    throw new InvalidOperationException($"{found.Name} has objects on it. Erase them first.");
                if (set && System.IO.Path.GetDirectoryName(s.DrawingFile?.Invoke()) is { } folder
                    && DrawingSet.HasFloor(folder, DrawingSet.Get(drawing, DrawingSet.NameKey), found.Name))
                    throw new InvalidOperationException($"{found.Name} has its own files. Remove them from the folder first.");
                drawing.Levels.Remove(found);
                if (Same(drawing.TraceLevel, found.Name)) drawing.TraceLevel = "";
                Levels.Annotate(drawing);
                break;
        }
        drawing.Changed();

        static bool Same(string a, string b) => a.Equals(b, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>A level as written on a drawing: metres above the datum, with its sign.</summary>
    internal static string Elevation(Drawing drawing, double value) =>
        (value * drawing.MetresPerUnit).ToString("+0.000;-0.000;±0.000", CultureInfo.InvariantCulture);

    private static IEnumerable<Prompt> LevelMark(Session s)
    {
        while (true)
        {
            var at = new Prompt(Ask.Point, "Pick the point to mark");
            yield return at;
            if (at.Entered) yield break;
            var floor = s.Drawing.Levels.FirstOrDefault(l => l.Name.Equals(s.Drawing.CurrentLevel, StringComparison.OrdinalIgnoreCase))?.Elevation ?? 0;
            var value = new Prompt(Ask.Text, $"Level <{Elevation(s.Drawing, floor)}>") { Rest = true };
            yield return value;
            var words = value.Entered ? Elevation(s.Drawing, floor) : value.Text;
            var h = s.Drawing.TextHeight;
            var layer = LayerFor(s, "A-ANNO-TEXT");
            var p = at.Point;
            s.Drawing.Add(new PolyEntity([new(p), new(p + new Pt(-h / 2, h * 0.75)), new(p + new Pt(h / 2, h * 0.75))], true) { Layer = layer });
            s.Drawing.Add(new LineEntity(p + new Pt(-h / 2, h * 0.75), p + new Pt(h * 5, h * 0.75)) { Layer = layer });
            s.Drawing.Add(new TextEntity(p + new Pt(h * 0.8, h), h, 0, words) { Layer = layer });
        }
    }
}
