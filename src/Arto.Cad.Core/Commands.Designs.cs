namespace Arto.Cad;

public sealed partial class Session
{
    /// <summary>The sizes last given to each design, offered again for the next one.</summary>
    private readonly Dictionary<string, Answers> designs = [];

    /// <summary>What a design would be drawn with now: the sizes last given, and the height to the next level.</summary>
    public Answers DesignAnswers(Design design)
    {
        if (ready is { } given)
        {
            ready = null;
            if (given.Design == design && !scripting) return given;
        }
        // A script says all that it wants, so that it draws the same whatever was drawn before.
        var answers = !scripting && designs.TryGetValue(design.Name, out var last) && last.Imperial == Drawing.Imperial ? last.Copy() : new Answers(design, Drawing.Imperial);
        design.Follow(answers, Drawing);
        answers.Set("Mark", design.FreeMark(Drawing));
        return answers;
    }

    private Answers? ready;

    /// <summary>Has the next command draw exactly these sizes, which came from the form.</summary>
    public void Ready(Answers answers)
    {
        Keep(answers);
        ready = answers.Copy();
    }

    public void Keep(Answers answers)
    {
        if (!scripting) designs[answers.Design.Name] = answers.Copy();
    }
}

public static partial class Commands
{
    // The window asks for the sizes in a form first; typed lines and scripts give them as options.
    private static IEnumerable<Prompt> DesignForm(Session s, string name) =>
        s.Scripting ? MakeDesign(s, name) : Do(() => s.Request("DESIGN", name));

    /// <summary>What can be typed to change a design: its inputs, and the choices of its kind by themselves.</summary>
    public static string[] DesignWords(Design design) =>
        [.. design.Inputs.Where(i => i.Key == "Kind").SelectMany(i => i.Choices!), .. design.Inputs.Select(i => i.Key)];

    private static IEnumerable<Prompt> AskInput(Session s, Answers answers, string key)
    {
        if (answers.Design.Inputs.FirstOrDefault(i => i.Key == "Kind")?.Choices is { } kinds && kinds.Contains(key))
        {
            answers.Set("Kind", key);
            yield break;
        }
        var input = answers.Design.Input(key);
        if (input.Choices is { } choices)
        {
            var word = new Prompt(Ask.Word, $"{input.Label} <{answers[key]}>", choices);
            yield return word;
            if (!word.Entered) answers.Set(key, word.Keyword);
        }
        else if (input.Text)
        {
            var text = new Prompt(Ask.Text, $"{input.Label} <{answers[key]}>");
            yield return text;
            if (!text.Entered) answers.Set(key, text.Text.Trim());
        }
        else if (input.Plain)
        {
            var number = new Prompt(Ask.Number, $"{input.Label} <{answers[key]}>");
            yield return number;
            if (!number.Entered) answers.Set(key, number.Value);
        }
        else
        {
            var size = new Prompt(Ask.Distance, $"{input.Label} <{Standards.Show(s.Drawing, answers.Number(key))}>");
            yield return size;
            if (!size.Entered) answers.Set(key, size.Value * s.Drawing.MetresPerUnit * 1000);
        }
    }

    private static string Described(Answers answers)
    {
        try { return answers.Design.Summary(answers).TrimEnd('.'); }
        catch (InvalidOperationException problem) { return problem.Message.TrimEnd('.'); }
    }

    private static IEnumerable<Prompt> MakeDesign(Session s, string name)
    {
        var design = Design.Of(name);
        var answers = s.DesignAnswers(design);
        Prompt at;
        while (true)
        {
            at = new Prompt(Ask.Point, $"{design.Corner} ({Described(answers)})", DesignWords(design))
            {
                Preview = design.Views.Length == 1 ? p => Preview(design.Views[0], p, 0) : null
            };
            yield return at;
            if (at.Entered) yield break;
            if (at.Keyword.Length == 0) break;
            foreach (var prompt in AskInput(s, answers, at.Keyword)) yield return prompt;
            s.Keep(answers);
        }
        var summary = design.Summary(answers);
        var angle = 0.0;
        if (design.Views.Length > 1)
        {
            var towards = new Prompt(Ask.Point, design.Way)
            {
                From = at.Point, Preview = p => p.DistanceTo(at.Point) > Geo.Eps ? Preview(design.Views[0], at.Point, (p - at.Point).Angle) : []
            };
            yield return towards;
            if (towards.Entered) yield break;
            if (towards.Point.DistanceTo(at.Point) <= Geo.Eps) throw new InvalidOperationException("Give a direction away from the corner.");
            angle = (towards.Point - at.Point).Angle;
        }
        Design.Place(s.Drawing, design.Made(s.Drawing, answers, design.Views[0], at.Point, angle), s.Drawing.CurrentLevel);
        s.Say($"{answers["Mark"]}: {summary}");
        foreach (var remark in design.Remarks(answers)) s.Say(remark);
        foreach (var view in design.Views.Skip(1))
        {
            var place = new Prompt(Ask.Point, $"Specify where the {view.ToLowerInvariant()} goes <none>") { Preview = p => Preview(view, p, 0) };
            yield return place;
            if (place.Entered) yield break;
            Design.Place(s.Drawing, design.Made(s.Drawing, answers, view, place.Point, 0), s.Drawing.CurrentLevel);
        }

        // The layers a ghost needs are only made once it is drawn.
        IEnumerable<Entity> Preview(string view, Pt p, double turn)
        {
            try { return design.Made(s.Drawing.Snapshot(), answers, view, p, turn); }
            catch (InvalidOperationException) { return []; }
        }
    }

    /// <summary>Changes the sizes of a staircase, lift, escalator or balustrade already drawn, in all its views.</summary>
    private static IEnumerable<Prompt> EditDesign(Session s)
    {
        var pick = new Prompt(Ask.Object, "Select a staircase, lift, escalator or balustrade");
        yield return pick;
        if (pick.Entered) yield break;
        var placed = DesignAt(s.Drawing, pick.Object!) ?? throw new InvalidOperationException("That was not drawn by STAIR, LIFT, ESCALATOR or BALUSTRADE.");
        var answers = placed.Answers.Copy();
        while (true)
        {
            var change = new Prompt(Ask.Word, $"What to change ({Described(answers)}) <done>", [.. DesignWords(placed.Design), "FOrm"]);
            yield return change;
            if (change.Entered) break;
            if (change.Keyword == "FOrm")
            {
                s.Request("DESIGNEDIT", placed.Anchor.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
                yield break;
            }
            foreach (var prompt in AskInput(s, answers, change.Keyword)) yield return prompt;
        }
        var summary = placed.Design.Summary(answers);
        var views = Design.Redraw(s.Drawing, placed, answers);
        s.Say($"{answers["Mark"]}: {summary} {views} view{(views == 1 ? "" : "s")} drawn again.");
        foreach (var remark in placed.Design.Remarks(answers)) s.Say(remark);
    }

    /// <summary>The design an object is part of.</summary>
    public static Design.Placed? DesignAt(Drawing drawing, Entity entity) => Design.Read(entity)
        ?? (entity.Group.Length == 0 ? null : drawing.Entities.Where(e => e.Group == entity.Group && e.Level == entity.Level).Select(Design.Read).FirstOrDefault(p => p is not null));
}
