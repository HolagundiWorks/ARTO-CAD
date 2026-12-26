using System.Globalization;

namespace Arto.Cad;

/// <summary>A room: its outline inside the walls, and what is written and finished in it.</summary>
public sealed record RoomEntity(IReadOnlyList<Pt> Outline, Pt At, string Name, double Height) : Entity, IComposite
{
    public int Number { get; init; }
    public string FloorFinish { get; init; } = "";
    public string WallFinish { get; init; } = "";
    public string CeilingFinish { get; init; } = "";
    public double CeilingHeight { get; init; }
    public override string Kind => "ROOM";

    public string Label => Number > 0 ? string.Create(CultureInfo.InvariantCulture, $"{Openings.Floor(Level)}-R{Number:00}") : "";
    /// <summary>The floor area in square drawing units.</summary>
    public double Area => Geo.Area(Sides().Cast<Curve>().ToList());
    public double Perimeter => Sides().Sum(s => s.Length);
    public IEnumerable<Seg> Sides() => Outline.Select((p, i) => new Seg(p, Outline[(i + 1) % Outline.Count]));

    public string AreaText(Drawing drawing) =>
        (Area * drawing.MetresPerUnit * drawing.MetresPerUnit).ToString("0.00", CultureInfo.InvariantCulture) + " m²";

    public IEnumerable<Entity> Parts(Drawing drawing)
    {
        var rows = new[] { Name, Label, AreaText(drawing) }.Where(r => r.Length > 0).ToList();
        for (var i = 0; i < rows.Count; i++)
            yield return new TextEntity(At + new Pt(0, Height * (1.6 * (rows.Count / 2.0 - i) - 1.3)), i == 0 ? Height : Height * 0.8, 0, rows[i], 1) { Layer = Layer };
    }

    // Picked by its writing; the outline lies on the walls and would get in their way.
    public override IEnumerable<Curve> Curves(Drawing drawing) => Parts(drawing).SelectMany(p => p.Curves(drawing));

    public override Entity Apply(Xf xf) => this with
    {
        Outline = Outline.Select(xf.Apply).ToArray(), At = xf.Apply(At), Height = Height * xf.Factor, CeilingHeight = CeilingHeight * xf.Factor
    };

    public override Entity Stretch(Func<Pt, bool> inside, Pt by) => this with
    {
        Outline = Outline.Select(p => inside(p) ? p + by : p).ToArray(), At = inside(At) ? At + by : At
    };

    public override IEnumerable<(string Kind, Pt Point)> Snaps(Drawing drawing) => [("insert", At)];
}
