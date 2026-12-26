using Xunit;

namespace Arto.Cad.Tests;

public class StairTests
{
    private static Session Run(params string[] lines)
    {
        var session = new Session(Drawing.New());
        var (ok, output) = session.Script(lines);
        Assert.True(ok, string.Join('\n', output));
        return session;
    }

    private static (double X, double Y) Size(Session s)
    {
        var outline = s.Drawing.Entities.OfType<PolyEntity>().Single().Vertices.Select(v => v.P).ToList();
        return (Math.Round(outline.Max(p => p.X) - outline.Min(p => p.X), 3), Math.Round(outline.Max(p => p.Y) - outline.Min(p => p.Y), 3));
    }

    [Fact]
    public void A_straight_stair_has_a_riser_line_for_every_riser_and_its_run_in_treads()
    {
        var session = Run("STAIR 0,0 1,0");
        var stair = Stair.For(3000, 1000, false, 175, 250);
        Assert.Equal(18, stair.Risers);
        Assert.Equal((4250, 1000), Size(session));
        var risers = session.Drawing.Entities.OfType<LineEntity>().Count(l => l.A.X == l.B.X && Math.Abs(l.A.Y - l.B.Y) == 1000);
        // The first and last risers are the ends of the outline.
        Assert.Equal(16, risers);
        Assert.All(session.Drawing.Entities, e => Assert.Equal("A-STRS", e.Layer));
    }

    [Fact]
    public void A_dogleg_turns_back_on_a_landing_and_rises_to_the_next_level()
    {
        var session = Run("LEVEL New Ground 0", "LEVEL New First 3500", "LEVEL Set Ground", "STAIR W 1200 D 0,0 0,1");
        // Twenty risers in two flights of nine treads, and a landing as deep as a flight is wide.
        Assert.Equal((2400, 9 * 250 + 1200), Size(session));
    }

    [Fact]
    public void A_stair_that_cannot_be_drawn_is_refused()
    {
        var session = new Session(Drawing.New());
        Assert.False(session.Script(["STAIR R 20000 0,0 1,0"]).Ok);
        Assert.Empty(session.Drawing.Entities);
    }
}
