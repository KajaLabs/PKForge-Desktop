using PKForge.App;
using PKForge.Chrome;
using SkiaSharp;

namespace PKForge.Desktop.Tests;

public class PixelScaleTests
{
    // What the app sets as it starts.
    public PixelScaleTests() => PixelArt.On = true;

    private static readonly SKRect Icon = new(0, 0, 32, 32);
    private static readonly SKSamplingOptions Hard = new(SKFilterMode.Nearest), Soft = new(SKFilterMode.Linear);

    private static int? Step(float scale, SKSamplingOptions how, SKRect? from = null) =>
        PixelScale.StepOf(SKMatrix.CreateScale(scale, scale), from ?? Icon, new SKRect(0, 0, (from ?? Icon).Width, (from ?? Icon).Height), how);

    [Theory]
    [InlineData(2.25f, 3)]
    [InlineData(1.5f, 2)]
    [InlineData(3.75f, 4)]
    public void ArtBetweenTwoSizesIsEnlargedToTheNextWholeOne(float scale, int step)
    {
        Assert.Equal(step, Step(scale, Hard));
        Assert.Equal(step, Step(scale, Soft));
    }

    [Fact]
    public void ArtThatFitsIsLeftAlone()
    {
        Assert.Null(Step(3, Hard));
        Assert.Null(Step(1, Soft));
        Assert.Null(Step(0.5f, Soft));
    }

    [Fact]
    public void PhotosAreLeftAlone() => Assert.Null(Step(1.5f, Soft, new SKRect(0, 0, 1200, 800)));

    [Fact]
    public void EveryPixelKeepsItsEdges()
    {
        using var bitmap = new SKBitmap(8, 8);
        for (var i = 0; i < 64; i++) bitmap.SetPixel(i % 8, i / 8, (i % 8 + i / 8) % 2 == 0 ? SKColors.White : SKColors.Black);
        using var art = SKImage.FromBitmap(bitmap);
        using var surface = SKSurface.Create(new SKImageInfo(36, 36));
        surface.Canvas.Scale(4.5f);
        PixelScale.Draw(surface.Canvas, art, null, new SKRect(0, 0, 8, 8), Soft, null);
        using var drawn = SKBitmap.FromImage(surface.Snapshot());
        // At 4.5 a row has 8 colours and at most one mixed pixel at each of the 7 edges.
        var mixed = Enumerable.Range(0, 36).Count(x => drawn.GetPixel(x, 2).Red is > 30 and < 225);
        Assert.InRange(mixed, 0, 7);
    }
}
