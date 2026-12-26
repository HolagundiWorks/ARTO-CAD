using Xunit;

namespace Arto.Cad.Tests;

public sealed class ViewTests
{
    private static Session Run(params string[] words)
    {
        var session = new Session(Drawing.New());
        var result = session.Script(words);
        Assert.True(result.Ok, string.Join('\n', result.Output));
        return session;
    }

    [Fact]
    public void A_discipline_tab_shows_only_its_layers_and_keeps_the_rest()
    {
        var session = Run("LINE 0,0 1000,0", "", "LIBRARY FURN-Desk 0,0", "", "TAB Plumbing", "LINE 0,0 0,500", "");
        var drawing = session.Drawing;
        Assert.Equal("P-PIPE", drawing.CurrentLayer);
        Assert.Equal(["A-WALL", "P-PIPE"], drawing.Entities.Where(drawing.Visible).Select(e => e.Layer));
        Assert.Equal(3, drawing.Entities.Count);
        Assert.True(session.Script(["TAB All"]).Ok);
        Assert.Equal(3, drawing.Entities.Count(drawing.Visible));
        Assert.Equal(3, Dxf.Read(System.Text.Encoding.UTF8.GetBytes(Dxf.Write(drawing))).Drawing.Entities.Count);
    }

    [Fact]
    public void Floor_lines_are_drawn_in_sections_and_elevations()
    {
        var session = Run("LINE 0,0 8000,0", "", "LEVEL New Ground 0", "LEVEL New First 3000", "LEVEL New Section-A 0");
        var drawing = session.Drawing;
        Assert.Equal("Section-A", drawing.CurrentLevel);
        var seen = drawing.Entities.Where(drawing.Visible).ToList();
        Assert.All(seen, e => Assert.Equal(Levels.Layer, e.Layer));
        Assert.Equal([0d, 3000d], seen.OfType<LineEntity>().Select(l => l.A.Y));
        Assert.Contains(seen.OfType<TextEntity>(), t => t.Text == "First +3.000");
        // A change of height moves the line, without a second copy.
        Assert.True(session.Script(["LEVEL Elevation First 3600"]).Ok);
        Assert.Equal([0d, 3600d], drawing.Entities.Where(drawing.Visible).OfType<LineEntity>().Select(l => l.A.Y));
    }

    [Fact]
    public void Levels_are_renamed_with_their_objects_and_kept_while_they_have_any()
    {
        var drawing = Drawing.New();
        Levels.Define(drawing, [new(null, "Ground", 0)]);
        drawing.Add(new LineEntity(default, new(100, 0)));
        Levels.Define(drawing, [new("Ground", "Stilt", 0), new(null, "Section-A", 0)]);
        Assert.Equal("Stilt", drawing.CurrentLevel);
        Assert.Equal("Stilt", drawing.Entities.Single(e => e.Layer != Levels.Layer).Level);
        Assert.Throws<InvalidOperationException>(() => Levels.Define(drawing, [new("Section-A", "Section-A", 0)]));
    }
}
