namespace Arto.Cad;

/// <summary>
/// An object drawn as simpler ones. The screen and the plot paint the parts, EXPLODE leaves them behind, and DXF holds
/// them as a block with the object's own description, so that it comes back as it was.
/// </summary>
public interface IComposite
{
    IEnumerable<Entity> Parts(Drawing drawing);
}

/// <summary>Writing and dimensions, which have no length or area to take off.</summary>
public interface IAnnotation : IComposite;

/// <summary>A paragraph. <see cref="At"/> is its top left corner; a <see cref="Width"/> of zero does not wrap.</summary>
public sealed record MTextEntity(Pt At, double Height, double Rotation, double Width, string Text) : Entity, IAnnotation
{
    private const double Spacing = 1.6;

    /// <summary>The lines as drawn: the typed ones, wrapped to the width.</summary>
    public IReadOnlyList<string> Rows()
    {
        var most = Width > 0 ? Math.Max(1, (int)(Width / (Height * 0.7))) : int.MaxValue;
        var rows = new List<string>();
        foreach (var typed in Text.Split('\n'))
        {
            var row = "";
            foreach (var word in typed.Split(' '))
            {
                if (row.Length == 0) row = word;
                else if (row.Length + 1 + word.Length <= most) row += " " + word;
                else { rows.Add(row); row = word; }
            }
            rows.Add(row);
        }
        return rows;
    }

    public (double Width, double Height) Size()
    {
        var rows = Rows();
        return (Width > 0 ? Width : rows.Max(r => r.Length) * Height * 0.7, Height * (1.3 + (rows.Count - 1) * Spacing));
    }

    private Pt[] Corners()
    {
        var (width, height) = Size();
        var u = Pt.Polar(Rotation, 1);
        var down = u.Left * -height;
        return [At, At + u * width, At + u * width + down, At + down];
    }

    public IEnumerable<Entity> Parts(Drawing drawing)
    {
        var down = Pt.Polar(Rotation, 1).Left * -Height;
        return Rows().Select((row, i) => (row, i)).Where(x => x.row.Length > 0)
            .Select(x => (Entity)new TextEntity(At + down * (1 + x.i * Spacing), Height, Rotation, x.row) { Layer = Layer });
    }

    public override IEnumerable<Curve> Curves(Drawing drawing)
    {
        var corners = Corners();
        return corners.Select((p, i) => (Curve)new Seg(p, corners[(i + 1) % 4]));
    }

    public override Entity Apply(Xf xf)
    {
        var angle = xf.Vector(Pt.Polar(Rotation, 1)).Angle;
        // Mirrored writing stays readable, so another corner becomes the top left one.
        if (xf.Mirrored && Math.Cos(angle) < -1e-9) angle += Math.PI;
        var along = Pt.Polar(angle, 1);
        var at = Corners().Select(xf.Apply).MinBy(p => Pt.Dot(p, along) - Pt.Dot(p, along.Left));
        return this with { At = at, Height = Height * xf.Factor, Width = Width * xf.Factor, Rotation = Geo.Positive(angle) };
    }

    public override Entity Stretch(Func<Pt, bool> inside, Pt by) => inside(At) ? this with { At = At + by } : this;
    public override IEnumerable<(string Kind, Pt Point)> Snaps(Drawing drawing) => [("insert", At)];
    public override string Kind => "MTEXT";
}
