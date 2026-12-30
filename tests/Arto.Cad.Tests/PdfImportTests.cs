using System.Text;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;
using Xunit;

namespace Arto.Cad.Tests;

public class PdfImportTests
{
    private const double Points = 72 / 25.4;

    private static T With<T>(byte[] pdf, Func<string, T> use)
    {
        var file = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(file, pdf);
            return use(file);
        }
        finally { File.Delete(file); }
    }

    /// <summary>A plan as plotted: 1:scale on paper, with arcs as the short strokes many programs write.</summary>
    private static byte[] Plotted(Drawing drawing, double scale)
    {
        var builder = new PdfDocumentBuilder();
        var page = builder.AddPage(1200, 1000);
        var k = drawing.MetresPerUnit * 1000 / scale * Points;
        PdfPoint At(Pt p) => new(p.X * k + 50, p.Y * k + 50);
        foreach (var entity in drawing.Entities)
            foreach (var curve in entity.Curves(drawing))
            {
                var steps = curve is ArcCurve ? 24 : 1;
                for (var i = 0; i < steps; i++) page.DrawLine(At(curve.At((double)i / steps)), At(curve.At((i + 1.0) / steps)), 0.2);
            }
        page.AddText("BEDROOM", 10, new(200, 500), builder.AddStandard14Font(Standard14Font.Helvetica));
        return builder.Build();
    }

    [Theory]
    [InlineData(false, "mm", 100)]
    [InlineData(true, "in", 96)]
    public void A_plotted_plan_comes_in_at_its_scale_and_its_walls_are_found(bool imperial, string units, double scale)
    {
        var plan = new PlainPlan(imperial, units);
        var loaded = With(Plotted(plan.Drawing, scale), f => PdfImport.Read(f));
        Assert.False(loaded.UnitsGiven);
        Assert.Contains(loaded.Drawing.Entities.OfType<TextEntity>(), t => t.Text == "BEDROOM" && t.Layer == PdfImport.Writing);
        Assert.Equal(2, loaded.Drawing.Entities.OfType<ArcEntity>().Count());

        loaded.Drawing.Enlarge(scale);
        var drawing = Drawing.New();
        drawing.ImportAsConcept(loaded.Drawing);
        var found = WallFinder.Find(drawing, drawing.Entities.Select(e => e.Id).ToList(), imperial);
        Assert.Equal(plan.Walls.Count, found.Walls.Count);
        Assert.Equal((2, 2), (found.Openings.Count(o => o.Window), found.Openings.Count(o => !o.Window)));
        var inch = imperial ? 25.4 : 25;
        Assert.Equal([36 * inch, 40 * inch], found.Openings.Where(o => !o.Window).Select(o => Components.Meant(o.Width, imperial)).Order());
    }

    [Fact]
    public void The_layers_a_pdf_kept_are_read()
    {
        // Two lines, each marked as belonging to a layer of the drawing it was plotted from.
        const string content = "/OC /L1 BDC 100 100 m 300 100 l S EMC /OC /L2 BDC 100 200 m 300 200 l S EMC 100 300 m 300 300 l S";
        string[] objects =
        [
            "<</Type/Catalog/Pages 2 0 R/OCProperties<</OCGs[5 0 R 6 0 R]/D<<>>>>>>", "<</Type/Pages/Kids[3 0 R]/Count 1>>",
            "<</Type/Page/Parent 2 0 R/MediaBox[0 0 600 600]/Contents 4 0 R/Resources<</Properties<</L1 5 0 R/L2 6 0 R>>>>>>",
            $"<</Length {content.Length}>>stream\n{content}\nendstream", "<</Type/OCG/Name(Outer Walls)>>", "<</Type/OCG/Name(DOORS)>>"
        ];
        var text = new StringBuilder("%PDF-1.5\n");
        var offsets = new List<int>();
        for (var i = 0; i < objects.Length; i++)
        {
            offsets.Add(text.Length);
            text.Append($"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }
        var table = text.Length;
        text.Append($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets) text.Append($"{offset:0000000000} 00000 n \n");
        text.Append($"trailer<</Size {objects.Length + 1}/Root 1 0 R>>\nstartxref\n{table}\n%%EOF");
        var loaded = With(Encoding.ASCII.GetBytes(text.ToString()), f => PdfImport.Read(f));
        Assert.Equal(["Outer Walls", "DOORS", "PDF"], loaded.Drawing.Entities.Select(e => e.Layer));
    }

    [Fact]
    public void A_page_without_lines_and_a_file_that_is_not_a_pdf_are_refused()
    {
        var builder = new PdfDocumentBuilder();
        builder.AddPage(200, 200);
        Assert.Throws<InvalidDataException>(() => With(builder.Build(), f => PdfImport.Read(f)));
        Assert.Throws<InvalidDataException>(() => With("not a pdf"u8.ToArray(), f => PdfImport.Read(f)));
        Assert.Throws<ArgumentException>(() => With(builder.Build(), f => PdfImport.Read(f, 2)));
    }
}
