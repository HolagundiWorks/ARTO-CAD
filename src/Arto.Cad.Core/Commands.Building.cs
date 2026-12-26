namespace Arto.Cad;

public static partial class Commands
{
    private static IEnumerable<Prompt> WallStyle(Session s)
    {
        var types = WallTypes.All(s.Drawing);
        s.Say(string.Join("  ·  ", types.Select(t => $"{t.Code} {t.Material} {t.Core:0}{(t.Finish > 0 ? $" + {t.Finish:0} each face" : "")}")));
        var code = new Prompt(Ask.Text, "Wall type to add or change (code)");
        yield return code;
        if (code.Entered) yield break;
        var name = code.Text.Trim().ToUpperInvariant();
        var was = types.FirstOrDefault(t => t.Code == name) ?? new WallType(name, "Brick", 230, 0, 3000);
        var material = new Prompt(Ask.Text, $"Material <{was.Material}>") { Rest = !s.Scripting };
        yield return material;
        var values = new[] { was.Core, was.Finish, was.Height };
        var asked = new[] { "Core thickness in mm", "Finish on each face in mm", "Height in mm" };
        for (var i = 0; i < values.Length; i++)
        {
            var size = new Prompt(Ask.Distance, $"{asked[i]} <{values[i]:0}>");
            yield return size;
            if (!size.Entered) values[i] = size.Value;
        }
        if (values[0] <= 0 || values[1] < 0) throw new ArgumentException("A wall needs a core, and a finish cannot be negative.");
        WallTypes.Set(s.Drawing, new(name, material.Entered ? was.Material : material.Text, values[0], values[1], values[2]));
        s.WallType = name;
        s.WallThickness = 0;
        // Walls already drawn of this type take its new make-up.
        var mm = 0.001 / s.Drawing.MetresPerUnit;
        foreach (var wall in s.Drawing.Entities.OfType<WallEntity>().Where(w => w.Type == name && s.Drawing.Editable(w)).ToArray())
            wall.Remake(s.Drawing, values[0] * mm, values[1] * mm, name);
    }

    private static IEnumerable<Prompt> Room(Session s)
    {
        while (true)
        {
            var pick = new Prompt(Ask.Point, "Pick inside a room", "Outline");
            yield return pick;
            if (pick.Entered) yield break;
            var outline = new List<Pt>();
            var at = pick.Point;
            if (pick.Keyword == "Outline")
            {
                while (true)
                {
                    var corner = new Prompt(Ask.Point, "Specify next corner of the room <close>")
                    {
                        From = outline.Count > 0 ? outline[^1] : null,
                        Preview = p => outline.Count > 0 ? [new PolyEntity([.. outline.Select(q => new Vertex(q)), new(p)], false)] : []
                    };
                    yield return corner;
                    if (corner.Entered) break;
                    outline.Add(corner.Point);
                }
                if (outline.Count < 3) continue;
                at = new(outline.Average(p => p.X), outline.Average(p => p.Y));
            }
            else
            {
                if (Boundary.Find(s.Drawing, pick.Point) is not { } found)
                {
                    if (s.Scripting) throw new InvalidOperationException("No closed room there.");
                    s.Say("No closed room there. Type Outline to pick its corners.");
                    continue;
                }
                outline = found;
            }
            var name = new Prompt(Ask.Text, $"Room name <{s.RoomName}>") { Rest = true };
            yield return name;
            if (!name.Entered) s.RoomName = name.Text.Trim().ToUpperInvariant();
            var floor = Openings.Floor(s.Drawing.CurrentLevel);
            var number = s.Drawing.Entities.OfType<RoomEntity>().Where(r => Openings.Floor(r.Level) == floor).Select(r => r.Number).DefaultIfEmpty(0).Max() + 1;
            var room = (RoomEntity)Add(s, new RoomEntity(outline, at, s.RoomName, s.Drawing.TextHeight)
            {
                Number = number, CeilingHeight = 3 / s.Drawing.MetresPerUnit, Layer = LayerFor(s, "A-AREA")
            });
            s.Say($"{room.Label} {room.Name}, {room.AreaText(s.Drawing)}.");
        }
    }
}

public sealed partial class Session
{
    public string WallType { get; set; } = "WT1";
    public string RoomName { get; set; } = "ROOM";
}
