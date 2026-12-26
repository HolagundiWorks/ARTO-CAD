using Xunit;

namespace Arto.Cad.Tests;

public class ImportTests
{
    [Fact]
    public void A_drawing_in_metres_comes_in_as_one_block_at_its_place_and_size()
    {
        var other = Drawing.New();
        other.Units = "m";
        other.Add(new LineEntity(new(2, 1), new(5, 1)));
        other.Add(new LineEntity(new(2, 1), new(2, 3)));
        var drawing = Drawing.New();

        var name = drawing.ImportAsBlock(other, "site plan.v2");

        Assert.Equal("SITE_PLAN_V2", name);
        var insert = Assert.IsType<InsertEntity>(Assert.Single(drawing.Entities));
        Assert.Equal(new Pt(2000, 1000), insert.At);
        var (min, max) = drawing.Extent()!.Value;
        Assert.Equal(new Pt(2000, 1000), min);
        Assert.Equal(new Pt(5000, 3000), max);
        Assert.Equal("SITE_PLAN_V2_2", drawing.ImportAsBlock(other, "site plan.v2"));
    }

    [Fact]
    public void A_file_without_units_is_said_to_have_none()
    {
        var drawing = Drawing.New();
        drawing.Add(new LineEntity(new(0, 0), new(1, 1)));
        var bytes = System.Text.Encoding.UTF8.GetBytes(Dxf.Write(drawing));
        Assert.True(Dxf.Read(bytes).UnitsGiven);
        var text = System.Text.Encoding.UTF8.GetString(bytes).Replace("$INSUNITS", "$NOTHING");
        Assert.False(Dxf.Read(System.Text.Encoding.UTF8.GetBytes(text)).UnitsGiven);
    }
}
