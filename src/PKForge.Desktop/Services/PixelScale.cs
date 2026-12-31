using System.Runtime.CompilerServices;
using PKForge.Chrome;
using SkiaSharp;

namespace PKForge.App;

/// <summary>
/// Pixel art at a size that is no whole number of times its own. PKForge's art is made for a screen 1080 pixels high; in a
/// window of another height its pixels would come out blurred, or some wider than others. Here a picture is first
/// enlarged by whole steps and then brought down the little that is left, so every pixel keeps its size and its edges.
/// </summary>
internal static class PixelScale
{
    // Larger ones are photos, covers and backgrounds: they were smooth to begin with.
    private const int Largest = 400;
    private const int MostPixels = 8_000_000;
    private const float Near = 0.01f;

    private sealed class Kept { public readonly Dictionary<(SKRectI Part, int Step), SKImage> Larger = []; }
    private static readonly ConditionalWeakTable<SKImage, Kept> Known = [];

    public static void Draw(SKCanvas canvas, SKImage image, SKRect? part, SKRect to, SKSamplingOptions how, SKPaint? paint)
    {
        var from = part ?? new SKRect(0, 0, image.Width, image.Height);
        if (StepOf(canvas.TotalMatrix, from, to, how) is { } step && Enlarged(image, SKRectI.Round(from), step) is { } large)
            canvas.DrawImage(large, to, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None), paint);
        else if (part is { } cut) canvas.DrawImage(image, cut, to, how, paint);
        else canvas.DrawImage(image, to, how, paint);
    }

    /// <summary>By how many whole steps to enlarge first; null when it is drawn well as it is.</summary>
    internal static int? StepOf(SKMatrix matrix, SKRect from, SKRect to, SKSamplingOptions how)
    {
        if (!PixelArt.On || how.UseCubic || from.Width < 1 || from.Height < 1 || from.Width > Largest || from.Height > Largest) return null;
        // A part that begins inside a pixel is no piece of pixel art.
        if (MathF.Abs(from.Left - MathF.Round(from.Left)) > Near || MathF.Abs(from.Top - MathF.Round(from.Top)) > Near
            || MathF.Abs(from.Width - MathF.Round(from.Width)) > Near || MathF.Abs(from.Height - MathF.Round(from.Height)) > Near) return null;
        var turned = matrix.SkewX != 0 || matrix.SkewY != 0;
        // Turned without smoothing: the steps are the look.
        if (turned && how.Filter == SKFilterMode.Nearest) return null;
        var x = MathF.Abs(to.Width / from.Width) * MathF.Sqrt(matrix.ScaleX * matrix.ScaleX + matrix.SkewY * matrix.SkewY);
        var y = MathF.Abs(to.Height / from.Height) * MathF.Sqrt(matrix.ScaleY * matrix.ScaleY + matrix.SkewX * matrix.SkewX);
        var most = MathF.Max(x, y);
        if (MathF.Min(x, y) <= 1 + Near || most > 16) return null;
        if (!turned && MathF.Abs(x - MathF.Round(x)) < Near && MathF.Abs(y - MathF.Round(y)) < Near && how.Filter == SKFilterMode.Nearest) return null;
        var step = (int)MathF.Ceiling(most - Near);
        return from.Width * from.Height * step * step > MostPixels ? null : step;
    }

    private static SKImage? Enlarged(SKImage image, SKRectI part, int step)
    {
        var kept = Known.GetOrCreateValue(image);
        lock (kept)
        {
            if (kept.Larger.TryGetValue((part, step), out var known)) return known;
            using var surface = SKSurface.Create(new SKImageInfo(part.Width * step, part.Height * step, SKImageInfo.PlatformColorType, SKAlphaType.Premul));
            if (surface is null) return null;
            surface.Canvas.Clear(SKColors.Transparent);
            surface.Canvas.DrawImage(image, part, new SKRect(0, 0, part.Width * step, part.Height * step), new SKSamplingOptions(SKFilterMode.Nearest));
            // A window that is being resized asks for a few sizes, a sheet of sprites for a few parts.
            if (kept.Larger.Count >= 64) kept.Larger.Clear();
            return kept.Larger[(part, step)] = surface.Snapshot();
        }
    }

    /// <summary>An icon for one of MAUI's own views, which smooth what they enlarge: large enough that they only make it smaller.</summary>
    public static byte[] Ready(byte[] png)
    {
        if (!PixelArt.On) return png;
        using var small = SKBitmap.Decode(png);
        if (small is null || Math.Max(small.Width, small.Height) > 64) return png;
        const int step = 8;
        using var large = small.Resize(new SKImageInfo(small.Width * step, small.Height * step, SKColorType.Rgba8888, SKAlphaType.Premul), new SKSamplingOptions(SKFilterMode.Nearest));
        using var data = large?.Encode(SKEncodedImageFormat.Png, 100);
        return data?.ToArray() ?? png;
    }
}
