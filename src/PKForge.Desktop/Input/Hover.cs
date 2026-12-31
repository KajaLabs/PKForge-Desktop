using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using PKForge.App.Views;
using SkiaSharp;
using SkiaSharp.Views.Maui.Controls;
using Colors = Avalonia.Media.Colors;
using Dispatcher = Avalonia.Threading.Dispatcher;
using Rect = Avalonia.Rect;
using SolidColorBrush = Avalonia.Media.SolidColorBrush;
using APoint = Avalonia.Point;
using AMatrix = Avalonia.Matrix;
using Window = Avalonia.Controls.Window;

namespace PKForge.App;

/// <summary>What a canvas has under the mouse: its shape in the canvas's pixels, and what it is cut by.</summary>
/// <param name="Shape">None: only the arrow changes, for what is as large as the page or moves about.</param>
public readonly record struct HoverSpot(SKPath? Shape, SKRect? Within = null)
{
    /// <summary>For a plate the canvas paints lit itself: 0 as it was, 1 with the mouse on it, 2 pressed. The canvas is painted again after it.</summary>
    public Action<int>? Paint { get; init; }
    /// <summary>Which plate that is.</summary>
    public object? Key { get; init; }
}

/// <summary>
/// What the mouse points at lights up and the arrow becomes a hand. A plate is painted lit by its own page; what has no
/// plate, or is a picture, gets a light from a layer over the window.
/// </summary>
internal static class Hover
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<View, List<Func<SKPoint, HoverSpot?>>> Canvases = [];
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Control, object> Views = [];
    private static readonly Cursor Hand = new(StandardCursorType.Hand);
    private static readonly HoverLight Light = new();
    private static Window? _window;
    private static APoint? _at;
    private static bool _down, _dragged, _asked;
    private static APoint _downAt;

    /// <summary>The mouse is what presses: its light is enough, the page needs none of its own.</summary>
    public static bool Lights => _down && _at is not null;

    /// <summary>What <paramref name="canvas"/> has at a point of it, in its pixels.</summary>
    public static void Follow(View canvas, Func<SKPoint, HoverSpot?> spot) => Canvases.GetValue(canvas, static _ => []).Add(spot);

    /// <summary>A place told by its corners.</summary>
    public static HoverSpot Box(SKRect where, float round = 4)
    {
        var path = new SKPath();
        path.AddRoundRect(where, round, round);
        return new(path);
    }

    /// <summary>What answers a tap on a page painted on the ribbon's cloth.</summary>
    public static HoverSpot? OnCloth(GiftCloth cloth, SKPoint at)
    {
        (SKRect Area, Action Tap)[] hits;
        // The park paints on a thread of its own.
        try { hits = [.. cloth.Hits]; }
        catch (Exception error) when (error is InvalidOperationException or ArgumentException) { return null; }
        for (var i = hits.Length - 1; i >= 0; i--)
        {
            if (!hits[i].Area.Contains(at)) continue;
            var (wide, high) = (hits[i].Area.Width / cloth.Unit, hits[i].Area.Height / cloth.Unit);
            if (wide * high > cloth.W * cloth.H * 0.14f) return null;
            using var place = new SKPath();
            place.AddRect(hits[i].Area);
            return Plate(cloth, place);
        }
        return null;
    }

    /// <summary>The plate of a cloth that a place stands for.</summary>
    public static HoverSpot Plate(GiftCloth cloth, SKPath place)
    {
        var shape = Outlines.Fit(place, cloth.Drawn, out var whole);
        var where = shape.Bounds;
        if (!whole || Outlines.Same(where, cloth.Unclaimed)) return new(shape);
        shape.Dispose();
        return new(null) { Key = where, Paint = how => cloth.Point(where, how) };
    }

    /// <summary>One of MAUI's own views that is a button.</summary>
    public static void Follow(Control view) => Views.AddOrUpdate(view, view);

    /// <summary>The window's content, with the light over it.</summary>
    public static Control Over(Control content) => new Panel { Children = { content, Light } };

    public static void Attach(Window window)
    {
        _window = window;
        window.AddHandler(InputElement.PointerMovedEvent, (_, e) =>
        {
            if (e.Pointer.Type != PointerType.Mouse) return;
            var at = e.GetPosition(window);
            if (_at == at) return;
            _at = at;
            if (_down && !_dragged && Math.Max(Math.Abs(at.X - _downAt.X), Math.Abs(at.Y - _downAt.Y)) > 8) _dragged = true;
            Look();
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        window.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            if (e.Pointer.Type != PointerType.Mouse || !e.GetCurrentPoint(window).Properties.IsLeftButtonPressed) return;
            (_down, _dragged, _downAt, _at) = (true, false, e.GetPosition(window), e.GetPosition(window));
            Look();
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        window.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
        {
            if (e.GetCurrentPoint(window).Properties.IsLeftButtonPressed) return;
            _down = false;
            Look();
        }, RoutingStrategies.Tunnel, handledEventsToo: true);
        window.PointerExited += (_, _) => Leave();
        window.Deactivated += (_, _) => Leave();
        // A page that closes or moves on under a mouse at rest: what is there now may be something else.
        new DispatcherTimer(TimeSpan.FromMilliseconds(120), DispatcherPriority.Background, (_, _) => { if (_at is not null && !_down) Look(); }).Start();
        // The keys have their own frame: the mouse's light waits until it moves again.
        window.AddHandler(InputElement.KeyDownEvent, (_, _) => Leave(), RoutingStrategies.Tunnel, handledEventsToo: true);
    }

    /// <summary>A page was painted again: something else may be under the mouse now.</summary>
    public static void Painted()
    {
        if (_at is null || _asked) return;
        _asked = true;
        Dispatcher.UIThread.Post(() => { _asked = false; Look(); }, DispatcherPriority.Input);
    }

    private static void Leave()
    {
        (_at, _down) = (null, false);
        Look();
    }

    private static void Look()
    {
        if (_window is not { } window) return;
        var found = _at is { } at && !(_down && _dragged) ? Find(window, at) : null;
        window.Cursor = found is null ? Cursor.Default : Hand;
        var how = found is null || _spot?.Spot.Paint is null ? 0 : _down ? 2 : 1;
        var now = how > 0 ? _spot : null;
        if (_painted is { } was && (now is not { } same || !ReferenceEquals(was.Canvas, same.Canvas) || !Equals(was.Spot.Key, same.Spot.Key)))
        {
            was.Spot.Paint!(0);
            Again(was.Canvas);
            _painted = null;
        }
        if (now is { } next && (_painted is null || how != _how))
        {
            next.Spot.Paint!(how);
            Again(next.Canvas);
            _painted = next;
        }
        _how = how;
        Light.Show(found is { Bounds.Width: > 0 } ? found : null, _down);
    }

    // The spot found last, and the one that is painted lit.
    private static (View Canvas, HoverSpot Spot)? _spot, _painted;
    private static int _how;

    private static void Again(View canvas)
    {
        if (canvas is SKCanvasView flat) flat.InvalidateSurface();
        else if (canvas is SKGLView deep) deep.InvalidateSurface();
    }

    private static Geometry? Find(Window window, APoint at)
    {
        _spot = null;
        for (var hit = window.InputHitTest(at) as Visual; hit is not null; hit = hit.GetVisualParent())
        {
            if (hit is not Control control) continue;
            if (Views.TryGetValue(control, out _)) return control.IsEffectivelyEnabled && control.TransformToVisual(window) is { } place
                ? new RectangleGeometry(new Rect(control.Bounds.Size), 6, 6) { Transform = new MatrixTransform(place) } : null;
            if (control is not (Avalonia.Controls.Maui.SkiaSharp.Views.Controls.SKCanvasViewControl or Avalonia.Controls.Maui.SkiaSharp.Views.Controls.SKGLViewControl)) continue;
            foreach (var (canvas, spots) in Canvases)
            {
                if (!ReferenceEquals(canvas.Handler?.PlatformView, control)) continue;
                var pixels = canvas switch { SKCanvasView flat => flat.CanvasSize.Width, SKGLView deep => deep.CanvasSize.Width, _ => 0 };
                if (pixels <= 0 || control.Bounds.Width <= 0) return null;
                if (window.TranslatePoint(at, control) is not { } inside || control.TransformToVisual(window) is not { } to) return null;
                var scale = pixels / control.Bounds.Width;
                SKPoint point = new((float)(inside.X * scale), (float)(inside.Y * scale));
                if (spots.Select(spot => spot(point)).FirstOrDefault(s => s is not null) is not { } it) return null;
                _spot = (canvas, it);
                if (it.Shape is null) return new RectangleGeometry();
                using var shape = it.Shape;
                Geometry form = Geometry.Parse(shape.ToSvgPathData());
                if (it.Within is { } cut) form = new CombinedGeometry(GeometryCombineMode.Intersect, form, new RectangleGeometry(new Rect(cut.Left, cut.Top, cut.Width, cut.Height)));
                form.Transform = new MatrixTransform(AMatrix.CreateScale(1 / scale, 1 / scale) * to);
                return form;
            }
            return null;
        }
        return null;
    }
}

/// <summary>The light itself: it comes quickly and goes a little slower.</summary>
internal sealed class HoverLight : Control
{
    private const double ComeMs = 70, GoMs = 130;

    private sealed class Lit(Geometry shape) { public Geometry Shape = shape; public double Strength; public bool On = true; }
    private readonly List<Lit> _lit = [];
    private bool _down, _asked;
    private TimeSpan? _last;

    public HoverLight() => IsHitTestVisible = false;

    public void Show(Geometry? shape, bool down)
    {
        var now = _lit.FirstOrDefault(l => l.On);
        if (shape is null && now is null && down == _down) return;
        // The same thing, painted again.
        if (shape is not null && now is not null && Same(shape.Bounds, now.Shape.Bounds))
        {
            var changed = down != _down;
            (now.Shape, _down) = (shape, down);
            if (changed) InvalidateVisual();
            return;
        }
        _down = down;
        if (now is not null) now.On = false;
        if (shape is not null) _lit.Add(new(shape));
        if (!Services.MotionSetting.Decorative)
        {
            _lit.RemoveAll(l => !l.On);
            foreach (var l in _lit) l.Strength = 1;
        }
        else Go();
        InvalidateVisual();
    }

    private static bool Same(Rect a, Rect b) =>
        Math.Abs(a.X - b.X) < 1.5 && Math.Abs(a.Y - b.Y) < 1.5 && Math.Abs(a.Width - b.Width) < 1.5 && Math.Abs(a.Height - b.Height) < 1.5;

    private void Go()
    {
        if (_asked || TopLevel.GetTopLevel(this) is not { } top) return;
        _asked = true;
        top.RequestAnimationFrame(time =>
        {
            _asked = false;
            var ms = _last is { } last ? Math.Clamp((time - last).TotalMilliseconds, 0, 50) : 16;
            _last = time;
            foreach (var l in _lit) l.Strength = l.On ? Math.Min(1, l.Strength + ms / ComeMs) : l.Strength - ms / GoMs;
            _lit.RemoveAll(l => l.Strength <= 0);
            InvalidateVisual();
            if (_lit.Any(l => !l.On || l.Strength < 1)) Go();
            else _last = null;
        });
    }

    public override void Render(DrawingContext context)
    {
        var tone = DialTone.Current;
        foreach (var l in _lit)
        {
            var fill = (l.On && _down ? 0.32 : 0.15) * (tone.Light ? 0.7 : 1);
            const double rim = 0.9;
            var ink = tone.Light ? Colors.Black : Colors.White;
            var edge = tone.Light ? tone.Rim : SKColors.White;
            // Its line stays inside.
            using var within = context.PushGeometryClip(l.Shape);
            context.DrawGeometry(new SolidColorBrush(ink, fill * l.Strength),
                new Pen(new SolidColorBrush(Avalonia.Media.Color.FromRgb(edge.Red, edge.Green, edge.Blue), rim * l.Strength), 3 * DesktopWindow.Scale), l.Shape);
        }
    }
}
