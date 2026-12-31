using SkiaSharp;

namespace PKForge.App;

/// <summary>
/// The plates a page painted. What answers a click is made larger than what is seen, or simpler; what lights up under
/// the mouse is the plate itself.
/// </summary>
internal static class Outlines
{
    private const int Steps = 24;

    /// <summary>What to light for a place that answers: the plate it stands for, or else its part of the plate it is on.</summary>
    public static SKPath Fit(SKPath place, IEnumerable<SKPath> plates) => Fit(place, plates, out _);

    /// <param name="whole">It is one of the plates, as it is.</param>
    public static SKPath Fit(SKPath place, IEnumerable<SKPath> plates, out bool whole)
    {
        var box = place.Bounds;
        SKPath? best = null, under = null;
        float most = 0.42f, least = float.MaxValue;
        foreach (var plate in plates)
        {
            var other = plate.Bounds;
            var shared = SKRect.Intersect(box, other);
            if (shared.IsEmpty || Area(shared) < Area(box) * 0.35f) continue;
            var (inPlace, inPlate, inBoth) = Count(place, plate, SKRect.Union(box, other));
            if (inPlace == 0 || inPlate == 0) continue;
            var alike = inBoth / (float)(inPlace + inPlate - inBoth);
            // The same plate painted twice is its shadow first.
            if (alike >= most - 0.02f && inPlate <= inPlace * 1.2f) (best, most) = (plate, Math.Max(most, alike));
            else if (inBoth >= inPlace * 0.6f && Area(other) < least) (under, least) = (plate, Area(other));
        }
        whole = best is not null;
        if (best is not null) return new SKPath(best);
        if (under is not null && place.Op(under, SKPathOp.Intersect) is { IsEmpty: false } part) return part;
        return new SKPath(place);
    }

    /// <summary>A shape without what covers its edge; something small in its middle leaves it whole.</summary>
    public static SKPath Under(SKPath shape, SKPath over)
    {
        using (over)
        {
            var (_, inOver, both) = Count(shape, over, SKRect.Union(shape.Bounds, over.Bounds));
            if (both < 3 || both >= inOver * 0.9f || shape.Op(over, SKPathOp.Difference) is not { IsEmpty: false } left) return shape;
            shape.Dispose();
            return left;
        }
    }

    /// <summary>The same plate, painted again.</summary>
    public static bool Same(SKRect a, SKRect b) =>
        MathF.Abs(a.Left - b.Left) < 0.7f && MathF.Abs(a.Top - b.Top) < 0.7f && MathF.Abs(a.Right - b.Right) < 0.7f && MathF.Abs(a.Bottom - b.Bottom) < 0.7f;

    private static float Area(SKRect r) => r.Width * r.Height;

    private static (int A, int B, int Both) Count(SKPath a, SKPath b, SKRect within)
    {
        var (inA, inB, both) = (0, 0, 0);
        for (var i = 0; i < Steps; i++)
            for (var j = 0; j < Steps; j++)
            {
                var (x, y) = (within.Left + (i + 0.5f) * within.Width / Steps, within.Top + (j + 0.5f) * within.Height / Steps);
                var (one, two) = (a.Contains(x, y), b.Contains(x, y));
                if (one) inA++;
                if (two) inB++;
                if (one && two) both++;
            }
        return (inA, inB, both);
    }
}
