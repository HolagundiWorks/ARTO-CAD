namespace Arto.Cad;

public static partial class Commands
{
    private static IEnumerable<Prompt> Wall(Session s)
    {
        var mm = 0.001 / s.Drawing.MetresPerUnit;
        var justify = "Centre";
        Prompt first;
        while (true)
        {
            var thick = s.WallThickness > 0 ? s.WallThickness : 230 * mm;
            first = new Prompt(Ask.Point, $"Specify start point (thickness {s.Drawing.Format(thick)}, {justify.ToLowerInvariant()})",
                "Thickness", "Centre", "Left", "Right");
            yield return first;
            if (first.Entered) yield break;
            if (first.Keyword.Length == 0) break;
            if (first.Keyword != "Thickness") { justify = first.Keyword; continue; }
            var enter = new Prompt(Ask.Distance, "Specify wall thickness");
            yield return enter;
            if (!enter.Entered && enter.Value > 0) s.WallThickness = enter.Value;
        }
        var t = s.WallThickness > 0 ? s.WallThickness : 230 * mm;
        // The picked points are the wall's centre, or the face that keeps the wall on their left or right.
        var (left, right) = justify switch { "Left" => (t, 0.0), "Right" => (0.0, t), _ => (t / 2, t / 2) };
        var layer = LayerFor(s, "A-WALL");
        var path = new List<Pt> { first.Point };
        var made = new List<int>();
        IEnumerable<LineEntity> Faces(IReadOnlyList<Pt> along, bool closed) =>
            Walls.Lines(along, closed, left, right).Select(l => l with { Layer = layer });
        void Show()
        {
            s.Drawing.Remove(made);
            made.Clear();
            if (path.Count > 1) made.AddRange(Faces(path, false).Select(l => s.Drawing.Add(l).Id));
        }
        // The finished wall replaces the lines shown while drawing, joined to the walls it meets.
        void Finish(bool closed)
        {
            s.Drawing.Remove(made);
            Walls.Build(s.Drawing, path, closed, left, right, layer);
        }
        while (true)
        {
            var next = new Prompt(Ask.Point, "Specify next point", "Close", "Undo")
            {
                From = path[^1], Preview = p => p.DistanceTo(path[^1]) > Geo.Eps ? Faces([path[^1], p], false) : []
            };
            yield return next;
            if (next.Entered)
            {
                Finish(false);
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
                Finish(true);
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
            var width = (door ? s.DoorWidth : s.WindowWidth) is var kept and > 0 ? kept : (door ? 900 : 1200) * mm;
            var pick = new Prompt(Ask.Point, $"Pick the middle of the {word} on a wall (width {s.Drawing.Format(width)})", "Width")
            {
                Preview = p => Walls.Find(s.Drawing, p) is { } at
                    ? [new LineEntity(at.Middle - at.Along * (width / 2), at.Middle + at.Along * (width / 2))] : []
            };
            yield return pick;
            if (pick.Entered) yield break;
            if (pick.Keyword == "Width")
            {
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
            Walls.Cut(s.Drawing, place, width);
            var name = door ? Walls.Door(s.Drawing, width, place.Thickness) : Walls.Window(s.Drawing, width, place.Thickness);
            s.Drawing.Add(new InsertEntity(name, place.Middle, scaleX, scaleY, place.Angle) { Layer = layer });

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
