using System;
using System.Collections.Generic;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using PointerEventArgs = Avalonia.Input.PointerEventArgs;

namespace Avalonia.Controls.Maui.SkiaSharp.Views.Controls;

/// <summary>
/// Avalonia control that provides a SkiaSharp raster drawing surface for <see cref="ISKCanvasView"/>.
/// </summary>
public class SKCanvasViewControl : Control
{
    /// <summary>
    /// How much a transform around the canvases enlarges them (PKForge Desktop scales its whole page to
    /// the window). The canvases paint at the pixels they end up on, so they stay sharp. Inherited.
    /// </summary>
    public static readonly AttachedProperty<double> ContentScaleProperty =
        AvaloniaProperty.RegisterAttached<SKCanvasViewControl, Control, double>("ContentScale", 1.0, inherits: true);

    /// <summary>Sets <see cref="ContentScaleProperty"/>.</summary>
    public static void SetContentScale(Control control, double value) => control.SetValue(ContentScaleProperty, value);

    /// <summary>Pixels to one unit of a control's own.</summary>
    internal static double ScalingOf(Control control) =>
        (TopLevel.GetTopLevel(control)?.RenderScaling ?? 1.0) * control.GetValue(ContentScaleProperty);

    private bool _enableTouchEvents;
    private bool _ignorePixelScaling;
    private WriteableBitmap? _bitmap;
    private TopLevel? _topLevel;
    private bool _paintPending;
    private bool _painting;
    private int _invalidateQueued;
    private List<Visual>? _watchedAncestors;

    /// <summary>
    /// Gets or sets whether pixel scaling should be ignored when reporting canvas size.
    /// </summary>
    public bool IgnorePixelScaling
    {
        get => _ignorePixelScaling;
        set
        {
            _ignorePixelScaling = value;
            InvalidateCanvas();
        }
    }

    /// <summary>
    /// Gets or sets whether touch events are enabled on this control.
    /// </summary>
    public bool EnableTouchEvents
    {
        get => _enableTouchEvents;
        set => _enableTouchEvents = value;
    }

    /// <summary>
    /// Gets or sets the callback invoked during paint surface operations.
    /// </summary>
    public Action<SKPaintSurfaceEventArgs>? PaintSurfaceAction { get; set; }

    /// <summary>
    /// Gets or sets the callback invoked for touch events. Return true if handled.
    /// </summary>
    public Func<SKTouchEventArgs, bool>? TouchAction { get; set; }

    /// <summary>
    /// Invalidates the canvas. The canvas is painted on the UI thread, outside the render pass,
    /// and requests made before the paint runs are merged into one paint. A request made while
    /// the canvas paints is painted on the next frame. Can be called from any thread.
    /// </summary>
    public void InvalidateCanvas()
    {
        // Below input, so a thread that keeps invalidating the canvas cannot hold up input. One
        // request at a time is queued, so a burst of requests is merged into one paint.
        if (!Dispatcher.CheckAccess())
        {
            if (Interlocked.Exchange(ref _invalidateQueued, 1) == 0)
                Dispatcher.Post(InvalidateQueued, DispatcherPriority.Background);
            return;
        }

        if (_paintPending)
            return;

        _paintPending = true;
        if (_painting && _topLevel != null)
            _topLevel.RequestAnimationFrame(_ => PaintCanvas());
        else
            Dispatcher.Post(PaintCanvas);
    }

    private void InvalidateQueued()
    {
        Interlocked.Exchange(ref _invalidateQueued, 0);
        InvalidateCanvas();
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);

        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel != null)
            _topLevel.ScalingChanged += OnScalingChanged;

        InvalidateCanvas();
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _pointers.LostAll();

        if (_topLevel != null)
        {
            _topLevel.ScalingChanged -= OnScalingChanged;
            _topLevel = null;
        }

        StopWatchingAncestors();

        // A bitmap that is being painted is disposed by the paint once it is done with it
        if (!_painting)
            _bitmap?.Dispose();
        _bitmap = null;
    }

    /// <inheritdoc/>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == BoundsProperty)
        {
            var (oldBounds, newBounds) = change.GetOldAndNewValue<Rect>();
            if (oldBounds.Size != newBounds.Size)
                InvalidateCanvas();
        }
        else if (change.Property == ContentScaleProperty || change.Property == IsVisibleProperty && IsVisible)
        {
            InvalidateCanvas();
        }
    }

    private void OnScalingChanged(object? sender, EventArgs e) => InvalidateCanvas();

    private void PaintCanvas()
    {
        _paintPending = false;

        // A paint queued before the canvas left the window; attaching requests a new one
        if (PaintSurfaceAction == null || !IsVisible || _topLevel == null)
            return;

        if (!IsEffectivelyVisible)
        {
            WatchAncestorsUntilVisible();
            return;
        }

        var scaling = ScalingOf(this);
        var viewSize = new PixelSize((int)Bounds.Width, (int)Bounds.Height);
        var pixelSize = new PixelSize((int)Math.Round(Bounds.Width * scaling), (int)Math.Round(Bounds.Height * scaling));
        if (pixelSize.Width <= 0 || pixelSize.Height <= 0)
            return;

        var dpi = new Vector(96 * scaling, 96 * scaling);
        if (_bitmap == null || _bitmap.PixelSize != pixelSize || _bitmap.Dpi != dpi)
        {
            _bitmap?.Dispose();
            _bitmap = new WriteableBitmap(
                pixelSize,
                dpi,
                SKImageInfo.PlatformColorType == SKColorType.Rgba8888 ? PixelFormat.Rgba8888 : PixelFormat.Bgra8888,
                AlphaFormat.Premul);
        }

        var bitmap = _bitmap;
        try
        {
            PaintBitmap(bitmap, PaintSurfaceAction, pixelSize, viewSize, scaling);
        }
        finally
        {
            // The canvas left the window during the paint
            if (bitmap != _bitmap)
                bitmap.Dispose();
        }

        InvalidateVisual();
    }

    private void PaintBitmap(WriteableBitmap bitmap, Action<SKPaintSurfaceEventArgs> paintSurface,
        PixelSize pixelSize, PixelSize viewSize, double scaling)
    {
        using (var framebuffer = bitmap.Lock())
        {
            var colorType = framebuffer.Format == PixelFormat.Rgba8888 ? SKColorType.Rgba8888 : SKColorType.Bgra8888;
            var rawInfo = new SKImageInfo(pixelSize.Width, pixelSize.Height, colorType, SKAlphaType.Premul);

            using var surface = SKSurface.Create(rawInfo, framebuffer.Address, framebuffer.RowBytes);
            if (surface == null)
                return;

            SKImageInfo info;
            if (_ignorePixelScaling)
            {
                info = rawInfo.WithSize(viewSize.Width, viewSize.Height);
                surface.Canvas.Scale((float)scaling);
            }
            else
            {
                info = rawInfo;
            }

            _painting = true;
            try
            {
                paintSurface(new SKPaintSurfaceEventArgs(surface, info, rawInfo));
            }
            finally
            {
                _painting = false;
            }
            surface.Flush();
        }
    }

    // A hidden ancestor keeps the canvas from being seen, so it is painted once the ancestors
    // that hide it are shown instead
    private void WatchAncestorsUntilVisible()
    {
        if (_watchedAncestors != null)
            return;

        _watchedAncestors = new List<Visual>();
        for (var ancestor = this.GetVisualParent(); ancestor != null; ancestor = ancestor.GetVisualParent())
        {
            ancestor.PropertyChanged += OnAncestorPropertyChanged;
            _watchedAncestors.Add(ancestor);
        }
    }

    private void StopWatchingAncestors()
    {
        if (_watchedAncestors == null)
            return;

        foreach (var ancestor in _watchedAncestors)
            ancestor.PropertyChanged -= OnAncestorPropertyChanged;
        _watchedAncestors = null;
    }

    private void OnAncestorPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property != IsVisibleProperty || !IsEffectivelyVisible)
            return;

        StopWatchingAncestors();
        InvalidateCanvas();
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        return new Size(
            double.IsInfinity(availableSize.Width) ? 0 : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? 0 : availableSize.Height);
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        base.Render(context);

        if (PaintSurfaceAction == null)
            return;

        // Keeps the whole control hit-testable, also before the first paint
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));

        // The source rect is in pixels: Avalonia's Skia backend reads it that way, so passing
        // the bitmap's DPI-scaled Size would crop a high-DPI bitmap
        if (_bitmap != null)
        {
            var pixelSize = _bitmap.PixelSize;
            // One of its pixels to one of the window's: nothing to smooth.
            using var sharp = context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.None });
            context.DrawImage(_bitmap, new Rect(0, 0, pixelSize.Width, pixelSize.Height), new Rect(_bitmap.Size));
        }
    }

    private readonly CanvasPointers _pointers;

    /// <summary>Creates the canvas.</summary>
    public SKCanvasViewControl() => _pointers = new(this, () => _enableTouchEvents, () => _ignorePixelScaling, () => TouchAction);

    /// <inheritdoc/>
    protected override void OnPointerPressed(PointerPressedEventArgs e) { base.OnPointerPressed(e); _pointers.Pressed(e); }
    /// <inheritdoc/>
    protected override void OnPointerMoved(PointerEventArgs e) { base.OnPointerMoved(e); _pointers.Moved(e); }
    /// <inheritdoc/>
    protected override void OnPointerReleased(PointerReleasedEventArgs e) { base.OnPointerReleased(e); _pointers.Released(e); }
    /// <inheritdoc/>
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e) { base.OnPointerWheelChanged(e); _pointers.Wheel(e); }
    /// <inheritdoc/>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e) { base.OnPointerCaptureLost(e); _pointers.Lost(e.Pointer); }
}
