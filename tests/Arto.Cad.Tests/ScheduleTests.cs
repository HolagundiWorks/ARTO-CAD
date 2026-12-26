using Xunit;

namespace Arto.Cad.Tests;

public class ScheduleTests
{
    private static Session Run(params string[] lines)
    {
        var session = new Session(Drawing.New());
        var (ok, output) = session.Script(lines);
        Assert.True(ok, string.Join('\n', output));
        return session;
    }

    [Fact]
    public void A_tag_reads_what_it_points_at_and_follows_it()
    {
        var s = Run("WALL 0,0 6000,0", "DOOR D1 2000,0 1700,800", "SPEC D1 Flush door");
        var door = s.Drawing.Entities.OfType<InsertEntity>().Single();
        // A click in the doorway itself, clear of the leaf.
        s.Script(["TAG 2100,0 3000,1500 "]);
        var tag = s.Drawing.Entities.OfType<TagEntity>().Single();
        Assert.Equal("GF-D01\nD1  900 × 2100\nFlush door", tag.Words(s.Drawing));
        var read = Dxf.Read(System.Text.Encoding.UTF8.GetBytes(Dxf.Write(s.Drawing))).Drawing;
        Assert.Equal(tag.Words(s.Drawing), read.Entities.OfType<TagEntity>().Single().Words(read));
        s.Script([$"ERASE #{door.Id} "]);
        Assert.Equal("?", tag.Words(s.Drawing));
    }

    [Fact]
    public void Schedules_and_areas_are_counted_from_the_drawing()
    {
        var s = Run("WALL 0,0 6000,0 6000,4000 0,4000 C", "DOOR D1 2000,0 1700,800", "DOOR D1 4000,0 4300,800", "WINDOW W1 3000,4000",
            "ROOM 3000,2000 Hall", "BUILTUP -115,-115 6115,4115", "PLOTLINE -3115,-4115 9115,6115");
        var openings = Schedules.Of(s.Drawing, "Openings");
        Assert.Equal(["D1", "Swing", "900", "2100", "", "2", "GF-D01 GF-D02", ""], openings.Rows[0]);
        var areas = Schedules.Of(s.Drawing, "Areas").Rows.ToDictionary(r => r[0], r => r[1]);
        Assert.Equal("21.75", areas["Total carpet area m²"]);
        Assert.Equal("4", areas["Setback on the south m"]);
        Assert.Equal("2", areas["Setback on the north m"]);
        s.Script(["SCHEDULE Openings Place 10000,10000"]);
        Assert.Contains(s.Drawing.Entities.OfType<TextEntity>(), t => t.Text == "Schedule of openings");
        Assert.StartsWith("Code,Kind,", Schedules.Csv(openings));
    }
}
