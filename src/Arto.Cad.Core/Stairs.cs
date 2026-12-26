namespace Arto.Cad;

/// <summary>A stair in plan. Sizes are in drawing units; a dog-leg is two flights side by side with a half landing.</summary>
public sealed record Stair(double Rise, double Width, bool Dogleg, int Risers, double Riser, double Going)
{
    /// <summary>Risers of at most <paramref name="riserMax"/>, and treads of <paramref name="going"/>.</summary>
    public static Stair For(double rise, double width, bool dogleg, double riserMax, double going)
    {
        var risers = (int)Math.Ceiling(rise / riserMax - 1e-9);
        risers = Math.Max(risers, dogleg ? 4 : 2);
        if (rise <= 0 || width <= 0 || risers > 200) throw new InvalidOperationException("The rise and width do not make a stair.");
        return new(rise, width, dogleg, risers, rise / risers, going);
    }

    /// <summary>The plan, starting at the right-hand corner of the first riser and climbing along <paramref name="angle"/>.</summary>
    public IEnumerable<Entity> Plan(Pt at, double angle, double textHeight, string layer)
    {
        var u = Pt.Polar(angle, 1);
        Pt P(double x, double y) => at + u * x + u.Left * y;
        Entity Line(double x1, double y1, double x2, double y2) => new LineEntity(P(x1, y1), P(x2, y2)) { Layer = layer };
        // Text that stays readable whichever way the stair runs.
        var turn = Math.Cos(angle) < -1e-9 ? angle + Math.PI : angle;
        Entity Word(double x, double y, string text, int align) => new TextEntity(P(x, y), textHeight, turn, text, align) { Layer = layer };

        var first = Dogleg ? (Risers + 1) / 2 : Risers;
        var second = Risers - first;
        var run = (Math.Max(first, second) - 1) * Going;
        var length = run + (Dogleg ? Width : 0);
        var across = Dogleg ? 2 * Width : Width;
        yield return new PolyEntity([new(P(0, 0)), new(P(length, 0)), new(P(length, across)), new(P(0, across))], true) { Layer = layer };
        // The ends of the outline are the first riser, and the last one of a straight flight.
        for (var i = 1; i < (Dogleg ? first : first - 1); i++) yield return Line(i * Going, 0, i * Going, Width);
        if (Dogleg)
        {
            yield return Line(0, Width, run, Width);
            // The second flight comes back from the landing.
            for (var i = 0; i < second; i++) yield return Line(run - i * Going, Width, run - i * Going, across);
            if ((first - 1) * Going < run) yield return Line(run, 0, run, Width);
        }

        var end = Dogleg ? run + Width / 2 : run - Going / 2;
        var head = Math.Min(Going * 0.6, Width / 6);
        yield return Line(Going / 2, Width / 2, end, Width / 2);
        if (Dogleg)
        {
            var back = run - (second - 1) * Going + Going / 2;
            yield return Line(end, Width / 2, end, Width * 1.5);
            yield return Line(end, Width * 1.5, back, Width * 1.5);
            yield return Line(back, Width * 1.5, back + head, Width * 1.5 + head / 2);
            yield return Line(back, Width * 1.5, back + head, Width * 1.5 - head / 2);
        }
        else
        {
            yield return Line(end, Width / 2, end - head, Width / 2 + head / 2);
            yield return Line(end, Width / 2, end - head, Width / 2 - head / 2);
        }
        yield return Word(Going, Width / 2 + textHeight / 2, "UP", 0);
    }
}
