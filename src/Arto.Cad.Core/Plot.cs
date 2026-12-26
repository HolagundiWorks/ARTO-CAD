using SkiaSharp;

namespace Arto.Cad;

/// <param name="Scale">The drawing scale's denominator, such as 100 for 1:100. Zero fits the area to the sheet.</param>
public sealed record PlotSettings(string Paper, double Scale, bool Mono, Pt? First = null, Pt? Second = null, bool RoomTints = false);

/// <summary>Plots to a PDF sheet: vector lines, black on white unless colour is asked for.</summary>
public static class Plot
{
    private const float PointsPerMm = 72 / 25.4f;
    private const float Margin = 10 * PointsPerMm;

    // Sheet sizes in millimetres, long side first.
    public static readonly IReadOnlyDictionary<string, (int Long, int Short)> Papers = new Dictionary<string, (int, int)>
    {
        ["A4"] = (297, 210), ["A3"] = (420, 297), ["A2"] = (594, 420), ["A1"] = (841, 594), ["A0"] = (1189, 841)
    };

    /// <summary>Writes the sheet and returns a note on the scale used and on anything cut off.</summary>
    /// <param name="logo">The firm's logo for the title plate, when there is one.</param>
    public static string Pdf(Drawing drawing, Stream target, PlotSettings settings, SKTypeface? font, string title, byte[]? logo = null)
    {
        if (!Papers.TryGetValue(settings.Paper, out var paper)) throw new ArgumentException("Choose A4, A3, A2, A1 or A0.");
        var points = settings.First is { } a && settings.Second is { } b
            ? [a, b]
            : drawing.Entities.Where(e => drawing.Visible(e) && e is not XLineEntity).SelectMany(e => Extent(drawing, e)).ToList();
        if (points.Count == 0) throw new InvalidOperationException("There is nothing to plot.");
        double left = points.Min(p => p.X), right = points.Max(p => p.X), bottom = points.Min(p => p.Y), top = points.Max(p => p.Y);
        var (width, height) = (Math.Max(right - left, 1e-9), Math.Max(top - bottom, 1e-9));
        var landscape = width >= height;
        var page = new SKSize((landscape ? paper.Long : paper.Short) * PointsPerMm, (landscape ? paper.Short : paper.Long) * PointsPerMm);
        // With project details there is a title plate down the right; without them, a title line at the foot.
        var plate = drawing.Info.Count > 0 ? TitleBlock.Width(paper.Short) : 0;
        var frame = new SKRect(Margin, Margin, page.Width - Margin, page.Height - Margin);
        var room = plate > 0 ? new SKRect(Margin + 2, Margin + 2, page.Width - Margin - plate - 2, page.Height - Margin - 2)
            : new SKRect(Margin, Margin, page.Width - Margin, page.Height - Margin - 6 * PointsPerMm);
        var fit = Math.Min(room.Width / width, room.Height / height);
        var scale = settings.Scale > 0 ? drawing.MetresPerUnit * 1000 / settings.Scale * PointsPerMm : fit;
        var used = settings.Scale > 0 ? settings.Scale : drawing.MetresPerUnit * 1000 * PointsPerMm / scale;
        var view = new DrawingView(scale, room.MidX - (left + right) / 2 * scale, room.MidY + (bottom + top) / 2 * scale);

        using var document = SKDocument.CreatePdf(target) ?? throw new IOException("The PDF could not be started.");
        var canvas = document.BeginPage(page.Width, page.Height);
        canvas.Save();
        canvas.ClipRect(room);
        Renderer.Draw(canvas, drawing, view, font, [], [], settings.Mono ? RenderStyle.Mono : RenderStyle.Colour, settings.RoomTints);
        canvas.Restore();
        using var paint = new SKPaint { IsAntialias = true, Color = SKColors.Black };
        using var face = new SKFont(font ?? SKTypeface.Default, 8);
        var note = settings.Scale > 0 ? $"1:{settings.Scale:0.##}" : $"Fit (about 1:{used:0})";
        if (plate > 0)
        {
            using var picture = logo is null ? null : SKBitmap.Decode(logo);
            TitleBlock.Draw(canvas, drawing, frame, plate, font, note, settings.Paper, picture);
        }
        else canvas.DrawText($"{title}    {note}    {settings.Paper}    {DateTime.Now:dd MMM yyyy}", page.Width - Margin, page.Height - Margin,
            SKTextAlign.Right, face, paint);
        document.EndPage();
        document.Close();
        return scale > fit * 1.0001 ? $"{note} on {settings.Paper}. The drawing is larger than the sheet and is cut off." : $"{note} on {settings.Paper}";
    }

    private static IEnumerable<Pt> Extent(Drawing drawing, Entity entity) => entity is IAnnotation annotation
        // Dimension and note text counts too.
        ? annotation.Parts(drawing).SelectMany(part => Geo.Flatten(part.Curves(drawing)))
        : Geo.Flatten(entity.Curves(drawing));
}
