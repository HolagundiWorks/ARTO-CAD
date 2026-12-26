namespace Arto.Cad;

public static partial class Commands
{
    private static IEnumerable<Prompt> Wall(Session s)
    {
        var mm = 0.001 / s.Drawing.MetresPerUnit;
        var justify = "Centre";
        Prompt first;
        // A typed thickness is a plain wall of that size; otherwise the wall is of its type.
        WallType Kind() => WallTypes.All(s.Drawing).FirstOrDefault(k => k.Code.Equals(s.WallType, StringComparison.OrdinalIgnoreCase))
            ?? WallTypes.All(s.Drawing)[0];
        double Whole() => s.WallThickness > 0 ? s.WallThickness : (Kind().Core + 2 * Kind().Finish) * mm;
        while (true)
        {
            var what = s.WallThickness > 0 ? "plain" : $"{Kind().Code} {Kind().Material}";
            first = new Prompt(Ask.Point, $"Specify start point ({what}, thickness {s.Drawing.Format(Whole())}, {justify.ToLowerInvariant()})",
                "Style", "Thickness", "Centre", "Left", "Right");
            yield return first;
            if (first.Entered) yield break;
            if (first.Keyword.Length == 0) break;
            if (first.Keyword == "Style")
            {
                var code = new Prompt(Ask.Text, $"Wall type ({string.Join(", ", WallTypes.All(s.Drawing).Select(k => k.Code))}) <{s.WallType}>");
                yield return code;
                if (code.Entered) continue;
                if (!WallTypes.All(s.Drawing).Any(k => k.Code.Equals(code.Text.Trim(), StringComparison.OrdinalIgnoreCase)))
                {
                    s.Say($"No wall type {code.Text}. WALLTYPE makes one.");
                    continue;
                }
                (s.WallType, s.WallThickness) = (code.Text.Trim().ToUpperInvariant(), 0);
                continue;
            }
            if (first.Keyword != "Thickness") { justify = first.Keyword; continue; }
            var enter = new Prompt(Ask.Distance, "Specify wall thickness");
            yield return enter;
            if (!enter.Entered && enter.Value > 0) s.WallThickness = enter.Value;
        }
        var t = Whole();
        var (finish, type) = s.WallThickness > 0 ? (0.0, "") : (Kind().Finish * mm, Kind().Code);
        // The picked points are the wall's centre, or the face that keeps the wall on their left or right.
        var (left, right) = justify switch { "Left" => (t, 0.0), "Right" => (0.0, t), _ => (t / 2, t / 2) };
        var layer = LayerFor(s, "A-WALL");
        if (finish > 0) EnsureLayer(s, "A-WALL-FNSH", 8);
        var path = new List<Pt> { first.Point };
        var made = 0;
        WallEntity Run(IReadOnlyList<Pt> along, bool closed)
        {
            // The wall is held by its centre, whichever face was picked.
            var centre = Walls.Beside(along, closed, (left - right) / 2);
            return new(centre, closed, t - 2 * finish, finish, type) { Layer = layer, Level = s.Drawing.CurrentLevel };
        }
        void Show()
        {
            if (made > 0) s.Drawing.Remove([made]);
            made = path.Count > 1 ? s.Drawing.Add(Run(path, false)).Id : 0;
        }
        // An end drawn into another wall runs to that wall's centre, so that the two join.
        void Done(bool closed)
        {
            if (made > 0) s.Drawing.Remove([made]);
            made = 0;
            if (path.Count < 2) return;
            var centre = Walls.Beside(path, closed, (left - right) / 2);
            // Against walls drawn as two face lines, as an imported plan has them, the new one is drawn the same way.
            if (centre.Any(p => Walls.Find(s.Drawing, p) is { First: not WallEntity }))
            {
                Walls.Build(s.Drawing, path, closed, left, right, layer);
                return;
            }
            if (!closed)
                foreach (var (end, next) in new[] { (0, 1), (centre.Count - 1, centre.Count - 2) })
                {
                    if (Walls.Find(s.Drawing, centre[end]) is not { } wall) continue;
                    var along = (centre[end] - centre[next]).Unit;
                    var across = Pt.Cross(wall.Along, along);
                    if (Math.Abs(across) < 0.1 || Math.Abs(Pt.Cross(wall.Along, centre[end] - wall.Middle)) > wall.Thickness / 2 + Geo.Eps) continue;
                    centre[end] = centre[next] + along * (Pt.Cross(wall.Along, wall.Middle - centre[next]) / across);
                }
            s.Drawing.Add(new WallEntity(centre, closed, t - 2 * finish, finish, type) { Layer = layer });
        }
        while (true)
        {
            var next = new Prompt(Ask.Point, "Specify next point", "Close", "Undo")
            {
                From = path[^1], Preview = p => p.DistanceTo(path[^1]) > Geo.Eps ? [Run([path[^1], p], false)] : []
            };
            yield return next;
            if (next.Entered)
            {
                Done(false);
                yield break;
            }
            if (next.Keyword == "Undo")
            {
                if (path.Count > 1) path.RemoveAt(path.Count - 1);
                Show();
                continue;
            }
            if (next.Keyword == "Close")
            {
                if (path.Count < 3) continue;
                Done(true);
                yield break;
            }
            if (next.Point.DistanceTo(path[^1]) <= Geo.Eps) continue;
            path.Add(next.Point);
            Show();
        }
    }

    private static IEnumerable<Prompt> Door(Session s) => Opening(s, true);
    private static IEnumerable<Prompt> WindowOpening(Session s) => Opening(s, false);

    private static IEnumerable<Prompt> Opening(Session s, bool door)
    {
        var mm = 0.001 / s.Drawing.MetresPerUnit;
        var word = door ? "door" : "window";
        while (true)
        {
            var group = door ? Standards.Door : Standards.Window;
            var type = Standards.Find(s.Drawing, group, door ? s.DoorType : s.WindowType);
            var width = type is not null ? type.Width * mm
                : (door ? s.DoorWidth : s.WindowWidth) is var kept and > 0 ? kept : (door ? 900 : 1200) * mm;
            var what = type is null ? "" : $"{type.Code} {type.Kind}, ";
            var pick = new Prompt(Ask.Point, $"Pick the middle of the {word} on a wall ({what}width {s.Drawing.Format(width)})",
                [.. Standards.All(s.Drawing, group).Select(t => t.Code), "Width"])
            {
                Preview = p => Walls.Find(s.Drawing, p) is { } at
                    ? [new LineEntity(at.Middle - at.Along * (width / 2), at.Middle + at.Along * (width / 2))] : []
            };
            yield return pick;
            if (pick.Entered) yield break;
            if (pick.Keyword is not ("" or "Width"))
            {
                if (door) s.DoorType = pick.Keyword;
                else s.WindowType = pick.Keyword;
                continue;
            }
            if (pick.Keyword == "Width")
            {
                if (door) s.DoorType = "";
                else s.WindowType = "";
                var enter = new Prompt(Ask.Distance, $"Specify {word} width");
                yield return enter;
                if (!enter.Entered && enter.Value > 0)
                    if (door) s.DoorWidth = enter.Value;
                    else s.WindowWidth = enter.Value;
                continue;
            }
            if (Walls.Find(s.Drawing, pick.Point) is not { } place)
            {
                if (s.Scripting) throw new InvalidOperationException("No wall there: a wall is two parallel lines.");
                s.Say("No wall there: a wall is two parallel lines.");
                continue;
            }
            var layer = LayerFor(s, door ? "A-DOOR" : "A-GLAZ");
            var (scaleX, scaleY) = (1.0, 1.0);
            if (door)
            {
                var swing = new Prompt(Ask.Point, "Pick the side it opens to, nearer the hinge")
                {
                    From = place.Middle, Preview = p => [Leaf(p)]
                };
                yield return swing;
                if (swing.Entered) yield break;
                (scaleX, scaleY) = Turn(swing.Point);
            }
            if (place.First is WallEntity && (place.FirstFace.Param(place.Middle - place.Along * (width / 2)) < -1e-9
                || place.FirstFace.Param(place.Middle + place.Along * (width / 2)) > 1 + 1e-9))
            {
                if (s.Scripting) throw new InvalidOperationException("The wall is not long enough there.");
                s.Say("The wall is not long enough there.");
                continue;
            }
            // A wall object opens itself where a door or window stands; plain face lines are cut.
            if (place.First is not WallEntity) Walls.Cut(s.Drawing, place, width);
            if (type is not null) Placing.Use(s.Drawing, group, type.Code);
            var name = type is not null ? Placing.Block(s.Drawing, group, type, place.Thickness)
                : door ? Walls.Door(s.Drawing, width, place.Thickness) : Walls.Window(s.Drawing, width, place.Thickness);
            var placed = (InsertEntity)s.Drawing.Add(new InsertEntity(name, place.Middle, scaleX, scaleY, place.Angle) { Layer = layer, Code = type?.Code ?? "" });
            s.Say($"{(door ? "Door" : "Window")} {placed.Code}, {Openings.Number(placed)}.");

            (double, double) Turn(Pt towards) => (Pt.Dot(towards - place.Middle, place.Along) > 0 ? -1 : 1,
                Pt.Dot(towards - place.Middle, place.Along.Left) < 0 ? -1 : 1);
            Entity Leaf(Pt towards)
            {
                var (x, y) = Turn(towards);
                var hinge = place.Middle - place.Along * (x * width / 2) + place.Along.Left * (y * place.Thickness / 2);
                return new LineEntity(hinge, hinge + place.Along.Left * (y * width));
            }
        }
    }
}

public static partial class Commands
{
    private static IEnumerable<Prompt> Stairs(Session s)
    {
        var drawing = s.Drawing;
        var mm = 0.001 / drawing.MetresPerUnit;
        // Up to the next level, when there is one above.
        var here = drawing.Levels.FirstOrDefault(l => l.Name.Equals(drawing.CurrentLevel, StringComparison.OrdinalIgnoreCase));
        var above = here is null ? null : drawing.Levels.Where(l => l.Elevation > here.Elevation).MinBy(l => l.Elevation);
        var rise = above is null ? 3000 * mm : above.Elevation - here!.Elevation;
        var (width, dogleg) = (s.StairWidth > 0 ? s.StairWidth : 1000 * mm, s.Dogleg);
        Prompt start;
        while (true)
        {
            start = new Prompt(Ask.Point,
                $"Specify the right-hand corner of the first step (rise {drawing.Format(rise)}, width {drawing.Format(width)}, {(dogleg ? "dog-leg" : "straight")})",
                "Rise", "Width", "Straight", "Dogleg");
            yield return start;
            if (start.Entered) yield break;
            if (start.Keyword.Length == 0) break;
            if (start.Keyword is "Straight" or "Dogleg") { s.Dogleg = dogleg = start.Keyword == "Dogleg"; continue; }
            var enter = new Prompt(Ask.Distance, start.Keyword == "Rise" ? "Specify floor-to-floor height" : "Specify flight width");
            yield return enter;
            if (enter.Entered || enter.Value <= 0) continue;
            if (start.Keyword == "Rise") rise = enter.Value;
            else s.StairWidth = width = enter.Value;
        }
        if (rise > 12000 * mm) throw new InvalidOperationException("A stair climbs one floor: the rise is more than 12 m.");
        var stair = Stair.For(rise, width, dogleg, 175 * mm, 250 * mm);
        var layer = EnsureLayer(s, "A-STRS", 2);
        var towards = new Prompt(Ask.Point, "Specify the direction of climbing")
        {
            From = start.Point,
            Preview = p => p.DistanceTo(start.Point) > Geo.Eps ? stair.Plan(start.Point, (p - start.Point).Angle, 125 * mm, layer) : []
        };
        yield return towards;
        if (towards.Entered) yield break;
        foreach (var part in stair.Plan(start.Point, (towards.Point - start.Point).Angle, 125 * mm, layer).ToList()) drawing.Add(part);
        s.Say($"{stair.Risers} risers of {stair.Riser / mm:0} mm, treads of {stair.Going / mm:0} mm, {(dogleg ? "two flights" : "one flight")}.");
    }
}
