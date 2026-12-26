using System.Text;
using Xunit;

namespace Arto.Cad.Tests;

public class AnnotationTests
{
    private static Session Run(params string[] lines)
    {
        var session = new Session(Drawing.New());
        var (ok, output) = session.Script(lines);
        Assert.True(ok, string.Join('\n', output));
        return session;
    }

    private static T Again<T>(Session session) where T : Entity
    {
        var read = Dxf.Read(Encoding.UTF8.GetBytes(Dxf.Write(session.Drawing)));
        Assert.Equal(0, read.Skipped);
        return Assert.IsType<T>(Assert.Single(read.Drawing.Entities));
    }

    [Fact]
    public void A_paragraph_wraps_to_its_width_and_keeps_typed_breaks()
    {
        var session = Run(@"MTEXT 0,0 2000 Provide a damp proof course\PSee detail 4 | grade M20 é");
        var text = Assert.IsType<MTextEntity>(Assert.Single(session.Drawing.Entities));
        Assert.Equal(["Provide a damp", "proof course", "See detail 4 |", "grade M20 é"], text.Rows());
        var read = Again<MTextEntity>(session);
        Assert.Equal(text.Text, read.Text);
        Assert.Equal(2000, read.Width);
        Assert.Equal(text.At, read.At);
    }

    [Fact]
    public void A_long_paragraph_survives_saving()
    {
        var long_ = string.Join(' ', Enumerable.Repeat("waterproofing", 80));
        var session = Run("MTEXT 0,0 0 " + long_);
        Assert.Equal(long_, Again<MTextEntity>(session).Text);
    }

    [Fact]
    public void Mirrored_writing_stays_readable_and_mirrored_in_place()
    {
        var text = new MTextEntity(new(100, 500), 100, 0, 1000, "Note");
        var across = (MTextEntity)text.Apply(Xf.Mirror(default, new(0, 1)));
        Assert.Equal(0, across.Rotation, 6);
        Assert.True(across.At.DistanceTo(new(-1100, 500)) < 1e-6, across.At.ToString());
        var over = (MTextEntity)text.Apply(Xf.Mirror(default, new(1, 0)));
        Assert.True(over.At.DistanceTo(new(100, -370)) < 1e-6, over.At.ToString());
    }

    [Fact]
    public void Another_programs_paragraph_keeps_its_lines_and_corner()
    {
        var dxf = "0\nSECTION\n2\nENTITIES\n0\nMTEXT\n8\n0\n10\n100\n20\n200\n40\n10\n41\n500\n71\n7\n1\n{\\fArial|b0;One}\\PTwo\n0\nENDSEC\n0\nEOF\n";
        var text = Assert.IsType<MTextEntity>(Assert.Single(Dxf.Read(Encoding.UTF8.GetBytes(dxf)).Drawing.Entities));
        Assert.Equal("One\nTwo", text.Text);
        // Attached at the bottom left, so the top left is one paragraph higher.
        Assert.Equal(200 + text.Size().Height, text.At.Y, 6);
    }
}
