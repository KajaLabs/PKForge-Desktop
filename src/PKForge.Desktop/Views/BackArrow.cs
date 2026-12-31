using PKForge.App.Theme;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

namespace PKForge.App.Views;

/// <summary>The way back, for the screens built from views instead of painted whole.</summary>
internal sealed class BackArrow : SKCanvasView
{
    private readonly Action _back;
    private int _lit;

    public BackArrow(Action back)
    {
        _back = back;
        (EnableTouchEvents, WidthRequest, HeightRequest) = (true, 64, 44);
        Touch += TouchGuard.Wrap("BackArrow", (_, args) =>
        {
            if (args.MouseButton == SKMouseButton.Right) return;
            args.Handled = true;
            if (args.ActionType == SKTouchAction.Released && SKRect.Create(CanvasSize).Contains(args.Location)) _back();
        });
        Hover.Follow(this, _ => new HoverSpot(null) { Key = this, Paint = how => _lit = how });
    }

    protected override void OnPaintSurface(SKPaintSurfaceEventArgs e)
    {
        var c = e.Surface.Canvas;
        c.Clear();
        var (w, h) = (e.Info.Width, e.Info.Height);
        var line = Math.Max(1, h / 30f);
        var plate = SKRect.Inflate(SKRect.Create(w, h), -line / 2, -line / 2);
        using var paint = new SKPaint { IsAntialias = true, Color = GiftInk.Mix(UiTokens.MenuBlueDeep.ToSKColor(), SKColors.White, _lit * 0.15f) };
        c.DrawRoundRect(plate, h * 0.1f, h * 0.1f, paint);
        (paint.Style, paint.StrokeWidth, paint.Color) = (SKPaintStyle.Stroke, line, UiTokens.OnVoid.WithAlpha(_lit > 0 ? 1 : 0.85f).ToSKColor());
        c.DrawRoundRect(plate, h * 0.1f, h * 0.1f, paint);
        // The same arrow as on the painted screens.
        var (k, x, y) = (h / 42f, w / 2f, h / 2f);
        using var arrow = new SKPath();
        SKPoint[] corners = [new(-10.5f, 0), new(-0.5f, -10), new(-0.5f, -4), new(10.5f, -4), new(10.5f, 4), new(-0.5f, 4), new(-0.5f, 10)];
        arrow.AddPoly([.. corners.Select(p => new SKPoint(x + p.X * k, y + p.Y * k))], true);
        (paint.Style, paint.Color) = (SKPaintStyle.Fill, UiTokens.OnVoid.ToSKColor());
        c.DrawPath(arrow, paint);
    }
}
