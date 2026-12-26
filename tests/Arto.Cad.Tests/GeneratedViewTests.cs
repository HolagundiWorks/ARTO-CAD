using Xunit;

namespace Arto.Cad.Tests;

public class GeneratedViewTests
{
    private static Session Run(params string[] lines)
    {
        var session = new Session(Drawing.New());
        var (ok, output) = session.Script(lines);
        Assert.True(ok, string.Join('\n', output));
        return session;
    }

    [Fact]
    public void A_section_and_an_elevation_are_drawn_from_the_walls_and_openings()
    {
        var s = Run("WALL 0,0 6000,0 6000,4000 0,4000 C", "DOOR D1 2000,0 1700,800", "WINDOW W1 6000,2000");
        var before = s.Drawing.Entities.Count;
        // Across the middle, looking north: both side walls are cut, the right one through its window.
        s.Script(["SECTION -1000,2000 7000,2000 3000,3000 0,10000"]);
        var cut = s.Drawing.Entities.Skip(before).OfType<PolyEntity>().Where(p => p.Layer == "A-SECT").ToList();
        double Bottom(PolyEntity p) => p.Vertices.Min(v => v.P.Y) - 10000;
        double Top(PolyEntity p) => p.Vertices.Max(v => v.P.Y) - 10000;
        Assert.Contains(cut, p => Bottom(p) == 0 && Top(p) == 3000);
        Assert.Contains(cut, p => Bottom(p) == 0 && Top(p) == 900);
        Assert.Contains(cut, p => Bottom(p) == 2100 && Top(p) == 3000);

        before = s.Drawing.Entities.Count;
        s.Script(["ELEVATION 0,-3000 6000,-3000 3000,0 0,20000"]);
        var seen = s.Drawing.Entities.Skip(before).OfType<PolyEntity>().Where(p => p.Layer == "A-ELEV").ToList();
        // The front wall and its door; the back wall is hidden behind it.
        Assert.Equal(2, seen.Count);
        Assert.Contains(seen, p => p.Vertices.Max(v => v.P.Y) == 22100);
    }

    [Fact]
    public void A_drawing_underneath_is_one_locked_block_that_can_be_read_again()
    {
        var other = Run("WALL 0,0 3000,0").Drawing;
        var s = Run("LINE 0,500 100,500 ");
        s.Change(d => References.Attach(d, other, References.Name("Survey.dxf"), "Survey.dxf"));
        var under = s.Drawing.Entities.OfType<InsertEntity>().Single();
        Assert.Equal(References.Layer, under.Layer);
        Assert.False(s.Drawing.Editable(under));
        var longer = Run("WALL 0,0 5000,0").Drawing;
        s.Change(d => References.Attach(d, longer, under.Block, "Survey.dxf"));
        Assert.Equal(5000, s.Drawing.Entities.OfType<InsertEntity>().Single().Curves(s.Drawing).Max(c => c.End.X), 6);
        var read = Dxf.Read(System.Text.Encoding.UTF8.GetBytes(Dxf.Write(s.Drawing))).Drawing;
        Assert.Equal([(under.Block, "Survey.dxf")], References.All(read));
        s.Script(["XREF Detach"]);
        Assert.Single(s.Drawing.Entities);
    }
}
