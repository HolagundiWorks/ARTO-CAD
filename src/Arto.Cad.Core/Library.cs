namespace Arto.Cad;

/// <summary>The symbols that come with ARTO CAD, kept as DXF files and loaded into a drawing as blocks.</summary>
public static class Library
{
    private const string Prefix = "library/";

    /// <summary>Names such as FURN-Sofa3, grouped by what comes before the hyphen.</summary>
    public static IReadOnlyList<string> Names { get; } = typeof(Library).Assembly.GetManifestResourceNames()
        .Where(n => n.StartsWith(Prefix, StringComparison.Ordinal))
        .Select(n => n[Prefix.Length..^4]).Order(StringComparer.OrdinalIgnoreCase).ToArray();

    public static readonly IReadOnlyDictionary<string, (string Title, string Layer)> Groups = new Dictionary<string, (string, string)>
    {
        ["FURN"] = ("Furniture", "A-FURN"), ["INTR"] = ("Interior", "A-FURN"), ["PLMB"] = ("Plumbing", "P-FIXT"),
        ["ELEC"] = ("Electrical", "E-LITE"), ["HVAC"] = ("Air conditioning and ventilation", "M-HVAC"),
        ["VEHC"] = ("Vehicles", "A-FURN"), ["LAND"] = ("Landscape", "L-SITE"),
        ["DOOR"] = ("Doors", "A-DOOR"), ["WIND"] = ("Windows", "A-GLAZ"),
        ["TREE"] = ("Trees", "L-SITE"), ["PALM"] = ("Conifers and palms", "L-SITE"),
        ["SHRB"] = ("Shrubs and hedges", "L-SITE"), ["PERN"] = ("Perennials and groundcover", "L-SITE")
    };

    public static string Group(string name) => name.Split('-')[0];

    /// <summary>A full name, or the part after the hyphen when only one symbol has it.</summary>
    public static string? Find(string wanted) =>
        Names.FirstOrDefault(n => n.Equals(wanted, StringComparison.OrdinalIgnoreCase))
        ?? (Names.Where(n => n[(n.IndexOf('-') + 1)..].Equals(wanted, StringComparison.OrdinalIgnoreCase)).Take(2).ToList() is [var only] ? only : null);

    /// <summary>A small black-on-white picture of the symbol, as a PNG.</summary>
    public static byte[] Preview(string name, int side)
    {
        var drawing = Drawing.New();
        foreach (var part in Load(drawing, name).Entities) drawing.Add(part with { Id = 0 });
        var points = drawing.Entities.SelectMany(e => Geo.Flatten(e.Curves(drawing))).ToList();
        double left = points.Min(p => p.X), right = points.Max(p => p.X), bottom = points.Min(p => p.Y), top = points.Max(p => p.Y);
        var scale = (side - 4) / Math.Max(Math.Max(right - left, top - bottom), 1e-9);
        var view = new DrawingView(scale, side / 2.0 - (left + right) / 2 * scale, side / 2.0 + (bottom + top) / 2 * scale);
        using var bitmap = new SkiaSharp.SKBitmap(side, side);
        using (var canvas = new SkiaSharp.SKCanvas(bitmap))
            Renderer.Draw(canvas, drawing, view, null, [], [], new RenderStyle(true, true));
        using var data = bitmap.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    /// <summary>The symbol as a block in the drawing's units, with its base at its middle.</summary>
    public static Block Load(Drawing drawing, string name)
    {
        using var stream = typeof(Library).Assembly.GetManifestResourceStream($"{Prefix}{name}.dxf")
            ?? throw new InvalidOperationException($"There is no symbol {name}.");
        using var bytes = new MemoryStream();
        stream.CopyTo(bytes);
        var source = Dxf.Read(bytes.ToArray()).Drawing;
        var parts = source.Entities.SelectMany(e => e is InsertEntity insert ? insert.Contents(source) : [e]).ToList();
        var points = parts.SelectMany(e => Geo.Flatten(e.Curves(source))).ToList();
        if (points.Count == 0) throw new InvalidOperationException($"The symbol {name} is empty.");
        var factor = source.MetresPerUnit / drawing.MetresPerUnit;
        var middle = new Pt((points.Min(p => p.X) + points.Max(p => p.X)) / 2, (points.Min(p => p.Y) + points.Max(p => p.Y)) / 2);
        var scale = Xf.Scale(default, factor);
        // Everything goes on layer 0, so that it takes the layer of where it is placed.
        return new(default, parts.Select((e, i) => e.Apply(Xf.Move(default(Pt) - middle)).Apply(scale) with { Id = -i - 1, Layer = "0" }).ToArray());
    }
}
