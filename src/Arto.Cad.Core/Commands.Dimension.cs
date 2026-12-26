namespace Arto.Cad;

public static partial class Commands
{
    /// <summary>
    /// Dimension chains outside the walls of the current level: the openings in the outer wall, then the walls,
    /// then the overall size. Walls at an angle are left to be dimensioned by hand.
    /// </summary>
    private static IEnumerable<Prompt> AutoDimension(Session s)
    {
        var side = new Prompt(Ask.Word, "Side <All>", "All", "Bottom", "Top", "Left", "Right");
        yield return side;
        var drawing = s.Drawing;
        var walls = drawing.Entities.OfType<WallEntity>().Where(drawing.Editable).ToList();
        var stretches = walls.SelectMany(w => w.Stretches().Select(stretch => (Wall: w, Stretch: stretch))).ToList();
        if (stretches.Count == 0) throw new InvalidOperationException("There are no walls on this level to dimension.");

        static bool Upright(Seg seg) => Math.Abs(seg.A.X - seg.B.X) <= 1e-6 * seg.Length;
        static bool Level(Seg seg) => Math.Abs(seg.A.Y - seg.B.Y) <= 1e-6 * seg.Length;

        // The outer faces of the walls.
        var faces = stretches.SelectMany(p =>
        {
            var half = (p.Stretch.B - p.Stretch.A).Unit.Left * (p.Wall.Thickness / 2);
            return (Pt[])[p.Stretch.A + half, p.Stretch.A - half, p.Stretch.B + half, p.Stretch.B - half];
        }).ToList();
        var min = new Pt(faces.Min(p => p.X), faces.Min(p => p.Y));
        var max = new Pt(faces.Max(p => p.X), faces.Max(p => p.Y));
        var layer = drawing.Layers.Any(l => l.Name == "A-ANNO-DIMS") ? "A-ANNO-DIMS" : drawing.CurrentLayer;
        var made = 0;

        foreach (var name in new[] { "Bottom", "Top", "Left", "Right" })
        {
            if (!side.Entered && side.Keyword != "All" && side.Keyword != name) continue;
            // Along the side, and the way out from the plan.
            var across = name is "Bottom" or "Top";
            var first = name is "Bottom" or "Left";
            var edge = across ? first ? min.Y : max.Y : first ? min.X : max.X;
            double Along(Pt p) => across ? p.X : p.Y;
            double Off(Pt p) => across ? p.Y : p.X;
            Pt Make(double along, double off) => across ? new(along, off) : new(off, along);
            var (from, to) = across ? (min.X, max.X) : (min.Y, max.Y);

            var walled = stretches.Where(p => across ? Upright(p.Stretch) : Level(p.Stretch)).Select(p => Along(p.Stretch.A));
            var outer = stretches.Where(p => (across ? Level(p.Stretch) : Upright(p.Stretch))
                && Math.Abs(Off(p.Stretch.A) - edge) <= p.Wall.Thickness).ToList();
            var openings = outer.SelectMany(p => p.Wall.Openings(drawing)
                .Where(o => Math.Abs(Off(o.Middle) - Off(p.Stretch.A)) <= p.Wall.Thickness
                    && Along(o.Middle) > Math.Min(Along(p.Stretch.A), Along(p.Stretch.B))
                    && Along(o.Middle) < Math.Max(Along(p.Stretch.A), Along(p.Stretch.B)))
                .SelectMany(o => new[] { Along(o.Middle) - o.Width / 2, Along(o.Middle) + o.Width / 2 })).ToList();

            var chains = new List<double[]>();
            double[] Stations(IEnumerable<double> inner) => inner.Append(from).Append(to)
                .Select(v => Math.Round(v, 4)).Distinct().Order().ToArray();
            if (openings.Count > 0) chains.Add(Stations(openings));
            chains.Add(Stations(walled));
            chains.Add(Stations([]));

            var gap = drawing.TextHeight * 3;
            var written = new List<double[]>();
            foreach (var chain in chains)
            {
                if (written.Any(w => w.SequenceEqual(chain))) continue;
                written.Add(chain);
                var line = edge + (first ? -1 : 1) * gap * (written.Count + 0.5);
                for (var i = 0; i + 1 < chain.Length; i++)
                {
                    drawing.Add(new DimEntity(Make(chain[i], edge), Make(chain[i + 1], edge), Make(chain[i], line), across ? "H" : "V", drawing.TextHeight)
                    { Layer = layer, Ends = drawing.DimEnds });
                    made++;
                }
            }
        }
        s.Say($"{made} dimensions added.");
    }
}
