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
    public void Each_tab_offers_its_own_blocks_and_lists_its_own_layers()
    {
        var drawing = Run("TAB Structural").Drawing;
        Assert.Subset(drawing.Layers.Select(l => l.Name).ToHashSet(), new HashSet<string> { "S-COLS", "S-BEAM", "S-LINT" });
        Assert.False(Disciplines.Offers("Structural", "FURN"));
        Assert.True(Disciplines.Offers("Plumbing", "PLMB"));
        Assert.False(Disciplines.Offers("Electrical", "DOOR"));
        // Every group offered on a tab is placed on a layer that tab shows. Concept moves what it places to the sketch layer.
        foreach (var tab in Disciplines.Tabs.Where(t => t.Name != "Concept"))
            foreach (var (group, value) in Library.Groups)
                if (Disciplines.Offers(tab.Name, group)) Assert.True(Disciplines.Shows(tab.Name, value.Layer), $"{tab.Name} {group}");
    }

    [Fact]
    public void Another_floor_and_another_discipline_show_underneath()
    {
        var session = Run("LINE 0,0 1000,0", "", "LEVEL New Ground 0", "LEVEL New First 3000", "TAB Plumbing", "LINE 0,0 0,500", "",
            "LEVEL Trace Ground");
        var drawing = session.Drawing;
        // The ground floor's wall is on a layer the plumbing tab reads against.
        Assert.Equal(["Ground"], drawing.Entities.Where(drawing.Traced).Select(e => e.Level));
        Assert.True(session.Script(["LEVEL Trace Off", "LIBRARY FURN-Desk 0,0", "", "TRACE Working"]).Ok);
        Assert.Equal(["A-FURN"], drawing.Entities.Where(drawing.Traced).Select(e => e.Layer));
        Assert.DoesNotContain(drawing.Entities.Where(drawing.Editable), e => e.Layer == "A-FURN");
    }

    [Fact]
    public void Lintels_span_the_openings_and_show_on_the_structural_tab()
    {
        var session = Run("WALL 0,0 6000,0", "", "DOOR 2000,0 2000,500", "", "WINDOW 4500,0", "", "LINTEL ALL ", "LINTEL ALL ");
        var drawing = session.Drawing;
        var lintels = drawing.Entities.OfType<PolyEntity>().Where(e => e.Layer == "S-LINT").ToList();
        Assert.Equal(2, lintels.Count);
        Assert.Equal(900 + 300, lintels[0].Vertices[1].P.X - lintels[0].Vertices[0].P.X, 3);
        Assert.True(session.Script(["TAB Structural"]).Ok);
        Assert.Equal(2, drawing.Entities.Count(e => e.Layer == "S-LINT" && drawing.Visible(e)));
        Assert.DoesNotContain(drawing.Entities.Where(drawing.Visible), e => e.Layer is "A-DOOR" or "A-GLAZ");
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
