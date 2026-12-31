using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Rendering.SceneGraph;
using Avalonia.Skia;
using Avalonia.Threading;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using PointerEventArgs = Avalonia.Input.PointerEventArgs;

namespace Avalonia.Controls.Maui.SkiaSharp.Views.Controls;

/// <summary>
/// Avalonia control that provides a SkiaSharp GL drawing surface for <see cref="ISKGLView"/>.
/// </summary>
public class SKGLViewControl : Control
{
    private bool _enableTouchEvents;
    private bool _ignorePixelScaling;
    private bool _hasRenderLoop;
    private DispatcherTimer? _renderTimer;
    private GRContext? _lastGRContext;

    /// <summary>
    /// Gets or sets whether to force software (CPU) rendering instead of GPU rendering.
    /// When true, the control always creates a raster surface even if a GPU context is available.
    /// This is useful for platforms like Browser/WASM where GPU rendering may not be reliable.
    /// </summary>
    public bool ForceSoftwareRendering { get; set; }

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
    /// Gets or sets whether the control continuously renders in a loop.
    /// </summary>
    public bool HasRenderLoop
    {
        get => _hasRenderLoop;
        set
        {
            if (_hasRenderLoop == value)
                return;

            _hasRenderLoop = value;

            if (_hasRenderLoop)
            {
                _renderTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, OnRenderTimerTick);
                _renderTimer.Start();
            }
            else
            {
                _renderTimer?.Stop();
            }
        }
    }

    /// <summary>
    /// Gets the current GRContext from the last render pass.
    /// </summary>
    public GRContext? GRContext => _lastGRContext;

    /// <summary>
    /// Gets or sets the callback invoked during paint surface operations.
    /// </summary>
    public Action<SKPaintGLSurfaceEventArgs>? PaintSurfaceAction { get; set; }

    /// <summary>
    /// Gets or sets the callback invoked when the GRContext changes.
    /// </summary>
    public Action<GRContext?>? GRContextChangedAction { get; set; }

    /// <summary>
    /// Gets or sets the callback invoked for touch events. Return true if handled.
    /// </summary>
    public Func<SKTouchEventArgs, bool>? TouchAction { get; set; }

    /// <summary>
    /// Invalidates the canvas, triggering a re-render on the UI thread.
    /// </summary>
    public void InvalidateCanvas()
    {
        this.Dispatcher.Post(() =>
        {
            base.InvalidateVisual();
        });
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

        var bounds = Bounds;
        if (bounds.Width <= 0 || bounds.Height <= 0)
            return;

        var scaling = SKCanvasViewControl.ScalingOf(this);
        var operation = new SkiaGLDrawOperation(
            new Rect(bounds.Size),
            PaintSurfaceAction,
            _ignorePixelScaling,
            ForceSoftwareRendering,
            scaling,
            this);
        context.Custom(operation);
    }

    /// <summary>
    /// Updates the cached GRContext and notifies if changed.
    /// </summary>
    internal void UpdateGRContext(GRContext? context)
    {
        if (_lastGRContext != context)
        {
            _lastGRContext = context;
            GRContextChangedAction?.Invoke(context);
        }
    }

    /// <inheritdoc/>
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _pointers.LostAll();
        _renderTimer?.Stop();
    }

    /// <inheritdoc/>
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (_hasRenderLoop)
        {
            _renderTimer ??= new DispatcherTimer(TimeSpan.FromMilliseconds(16), DispatcherPriority.Render, OnRenderTimerTick);
            _renderTimer.Start();
        }
    }

    private void OnRenderTimerTick(object? sender, EventArgs e)
    {
        base.InvalidateVisual();
    }

    private readonly CanvasPointers _pointers;

    /// <summary>Creates the canvas.</summary>
    public SKGLViewControl() => _pointers = new(this, () => _enableTouchEvents, () => _ignorePixelScaling, () => TouchAction);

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

    private class SkiaGLDrawOperation : ICustomDrawOperation
    {
        private readonly Action<SKPaintGLSurfaceEventArgs> _paintAction;
        private readonly bool _ignorePixelScaling;
        private readonly bool _forceSoftwareRendering;
        private readonly double _scaling;
        private readonly SKGLViewControl _owner;

        public SkiaGLDrawOperation(
            Rect bounds,
            Action<SKPaintGLSurfaceEventArgs> paintAction,
            bool ignorePixelScaling,
            bool forceSoftwareRendering,
            double scaling,
            SKGLViewControl owner)
        {
            Bounds = bounds;
            _paintAction = paintAction;
            _ignorePixelScaling = ignorePixelScaling;
            _forceSoftwareRendering = forceSoftwareRendering;
            _scaling = scaling;
            _owner = owner;
        }

        public Rect Bounds { get; }

        public void Dispose()
        {
        }

        public bool Equals(ICustomDrawOperation? other) => other is SkiaGLDrawOperation;

        public bool HitTest(Point p) => Bounds.Contains(p);

        public void Render(ImmediateDrawingContext context)
        {
            var leaseFeature = context.TryGetFeature<ISkiaSharpApiLeaseFeature>();
            if (leaseFeature == null)
                return;

            using var lease = leaseFeature.Lease();
            var canvas = lease?.SkCanvas;
            var grContext = lease?.GrContext;
            if (canvas == null)
                return;

            _owner.UpdateGRContext(grContext);

            var pixelWidth = (int)Math.Round(Bounds.Width * _scaling);
            var pixelHeight = (int)Math.Round(Bounds.Height * _scaling);

            if (pixelWidth <= 0 || pixelHeight <= 0)
                return;

            var useGpu = grContext != null && !_forceSoftwareRendering;

            // Use Rgba8888 for GPU surfaces — BGRA is not supported by WebGL/OpenGL ES.
            // For CPU raster, use the platform's native color type for best performance.
            var colorType = useGpu ? SKColorType.Rgba8888 : SKImageInfo.PlatformColorType;
            var rawInfo = new SKImageInfo(pixelWidth, pixelHeight, colorType, SKAlphaType.Premul);

            // Create a dedicated surface sized to our control's bounds.
            // The lease surface is the entire window — passing it to the callback
            // would expose wrong dimensions and canvas transforms to the consumer.
            // Use a GPU-backed surface when a GRContext is available, falling back to CPU raster.
            // ForceSoftwareRendering bypasses GPU even when a context is available (useful for Browser/WASM).
            using var surface = useGpu
                ? SKSurface.Create(grContext!, false, rawInfo)
                : SKSurface.Create(rawInfo);
            if (surface == null)
                return;

            var surfaceCanvas = surface.Canvas;

            SKImageInfo info;
            if (_ignorePixelScaling)
            {
                info = new SKImageInfo((int)Bounds.Width, (int)Bounds.Height, colorType, SKAlphaType.Premul);
                surfaceCanvas.Scale((float)_scaling);
            }
            else
            {
                info = rawInfo;
            }

            var renderTarget = new GRBackendRenderTarget(pixelWidth, pixelHeight, 0, 8, new GRGlFramebufferInfo(0, 0x8058)); // GL_RGBA8
            var args = new SKPaintGLSurfaceEventArgs(surface, renderTarget, GRSurfaceOrigin.BottomLeft, info, rawInfo);
            _paintAction(args);

            // Blit the result onto the lease canvas at the control's position
            surface.Flush();
            using var image = surface.Snapshot();
            canvas.Save();
            canvas.Scale(1.0f / (float)_scaling);
            canvas.DrawImage(image, 0, 0);
            canvas.Restore();
        }
    }
}
