using System.Text;
using Xunit;

namespace Arto.Cad.Tests;

public class LevelTests
{
    private static Session Run(params string[] lines)
    {
        var session = new Session(Drawing.New());
        var (ok, output) = session.Script(lines);
        Assert.True(ok, string.Join('\n', output));
        return session;
    }

    private static int Shown(Session s) => s.Drawing.Entities.Count(s.Drawing.Visible);

    [Fact]
    public void The_first_level_takes_the_drawing_and_the_grid_stays_on_every_level()
    {
        var session = Run("GRID 0,0 4000 3000", "LINE 0,0 1000,0", "", "LEVEL New Ground 0", "LEVEL New First 3000");
        var grid = session.Drawing.Entities.Count(e => e.Layer.StartsWith("A-GRID", StringComparison.Ordinal));
        Assert.Equal("First", session.Drawing.CurrentLevel);
        Assert.Equal(grid, Shown(session));
        Assert.True(session.Script(["CIRCLE 0,0 100"]).Ok);
        Assert.Equal("First", session.Drawing.Entities[^1].Level);
        Assert.True(session.Script(["LEVEL Set ground"]).Ok);
        Assert.Equal(grid + 1, Shown(session));
    }

    [Fact]
    public void Objects_are_copied_to_a_level_and_a_traced_level_cannot_be_edited()
    {
        var session = Run("LINE 0,0 1000,0", "", "LEVEL New Ground 0", "LEVEL New First 3000", "LEVEL Set Ground", "LEVEL Copy First",
            "LEVEL Set First", "LEVEL Trace Ground");
        Assert.Equal(2, session.Drawing.Entities.Count);
        Assert.Equal(1, Shown(session));
        var below = session.Drawing.Entities[0];
        Assert.True(session.Drawing.Traced(below));
        Assert.False(session.Drawing.Editable(below));
        Assert.True(session.Script(["ERASE ALL"]).Ok);
        Assert.Equal("Ground", Assert.Single(session.Drawing.Entities).Level);
    }

    [Fact]
    public void Levels_are_kept_in_the_drawing_file()
    {
        var session = Run("LINE 0,0 1000,0", "", "CIRCLE 0,0 100", "LEVEL New Ground 0", "LEVEL New Basement -2400", "RECTANG 0,0 100,100",
            "LEVEL Trace Ground");
        var read = Dxf.Read(Encoding.UTF8.GetBytes(Dxf.Write(session.Drawing))).Drawing;
        Assert.Equal(session.Drawing.Levels, read.Levels);
        Assert.Equal(("Basement", "Ground"), (read.CurrentLevel, read.TraceLevel));
        Assert.Equal(["Ground", "Ground", "Basement"], read.Entities.Select(e => e.Level));
    }

    [Theory]
    [InlineData("LEVEL Set Roof")]
    [InlineData("LEVEL New Ground 3000")]
    [InlineData("LEVEL New Roof high")]
    [InlineData("LEVEL Delete Ground")]
    public void Wrong_level_input_changes_nothing(string line)
    {
        var session = Run("LEVEL New Ground 0");
        Assert.False(session.Script([line]).Ok);
        Assert.Equal("Ground", Assert.Single(session.Drawing.Levels).Name);
    }

    [Fact]
    public void A_level_mark_reads_the_current_level_in_metres()
    {
        var session = Run("LEVEL New First 3000", "LEVELMARK 0,0");
        Assert.Contains(session.Drawing.Entities, e => e is TextEntity { Text: "+3.000" });
    }
}
