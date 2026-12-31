using PKForge.Domain;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Maui.Platform;
using Avalonia.Platform.Storage;
using SkiaSharp;
using AMatrix = Avalonia.Media.ScaleTransform;
using Grid = Avalonia.Controls.Grid;
using Window = Avalonia.Controls.Window;

namespace PKForge.App;

/// <summary>
/// PKForge's window. The pages are laid out for a handheld's screen, <see cref="ScreenWidth"/> by
/// <see cref="ScreenHeight"/> units: whatever its size, the window shows that screen, larger or smaller, and
/// the painted pages draw at its real pixels. A window of another shape gets more room on its longer side.
/// </summary>
internal static class DesktopWindow
{
    /// <summary>The AYN Thor's top screen, the one every page was made on, in its own units.</summary>
    public const double ScreenWidth = 960, ScreenHeight = 540;

    private static MauiAvaloniaWindow? _window;
    private static LayoutTransformControl? _frame;
    private static Grid? _root;
    private static DisplayInfo _told;

    public static event EventHandler<DisplayInfoChangedEventArgs>? DisplayChanged;

    public static MauiAvaloniaWindow? Top => _window;
    /// <summary>Everything in the window is in here: what is added goes over the page.</summary>
    public static Grid? Root => _window is { IsVisible: true } ? _root : null;

    private static Action? _whenMade;
    /// <summary>Runs once the window has its page.</summary>
    public static void WhenMade(Action then)
    {
        if (_window is { IsVisible: true }) then();
        else _whenMade += then;
    }

    /// <summary>How many of the window's own units one of the pages' takes.</summary>
    public static double Scale { get; private set; } = 1;

    /// <summary>Pixels to one of the pages' units.</summary>
    public static double Density => Scale * (_window?.RenderScaling ?? 1);

    public static DisplayInfo Display
    {
        get
        {
            // Before there is a window: the size it is about to open with.
            var (w, h, s) = _window is { ClientSize: { Width: > 0, Height: > 0 } size } window ? (size.Width, size.Height, window.RenderScaling) : (1440.0, 810.0, 1.0);
            return new(Math.Round(w * s), Math.Round(h * s), ScaleFor(w, h) * s / Services.UiScaleSetting.AppliedLayoutFactor,
                w >= h ? DisplayOrientation.Landscape : DisplayOrientation.Portrait, DisplayRotation.Rotation0);
        }
    }

    private static double ScaleFor(double width, double height) =>
        Math.Max(0.5, Math.Min(width / ScreenWidth, height / ScreenHeight)) * Services.UiScaleSetting.AppliedLayoutFactor;

    /// <summary>Takes the window MAUI made, before it is shown.</summary>
    public static void Adopt(MauiAvaloniaWindow window)
    {
        _window = window;
        _root = (Grid)window.Content!;
        window.Content = null;
        _frame = new LayoutTransformControl { Child = _root };
        window.Content = Hover.Over(_frame);
        window.Background = Avalonia.Media.Brushes.Black;
        Crisp(_frame);
        Fit();
        window.PropertyChanged += (_, change) => { if (change.Property == TopLevel.ClientSizeProperty) Fit(); };
        window.ScalingChanged += (_, _) => Fit();
        window.Closing += (_, _) => WindowPlace.Keep(window);
        using (var icon = Avalonia.Platform.AssetLoader.Open(new Uri("avares://PKForge/Assets/pkforge.png"))) window.Icon = new WindowIcon(icon);
        window.Opened += (_, _) => { var then = _whenMade; _whenMade = null; then?.Invoke(); };
    }

    /// <summary>The pixel face without smoothing, as the painted pages draw it.</summary>
    internal static void Crisp(Control over) => Avalonia.Media.RenderOptions.SetTextRenderingMode(over,
        PKForge.Chrome.PixelArt.On ? Avalonia.Media.TextRenderingMode.Alias : Avalonia.Media.TextRenderingMode.Antialias);

    /// <summary>The look may have changed.</summary>
    public static void Restyle() { if (_frame is { } frame) Crisp(frame); }

    /// <summary>MAUI gave the window a size of its own: the player's comes last.</summary>
    public static void Place()
    {
        if (_window is not { } window) return;
        window.MinWidth = 640;
        window.MinHeight = 360;
        WindowPlace.Restore(window);
    }

    private static void Fit()
    {
        if (_window is not { } window || _frame is not { } frame) return;
        var size = window.ClientSize;
        if (size.Width <= 0 || size.Height <= 0) return;
        var scale = ScaleFor(size.Width, size.Height);
        if (scale != Scale || frame.LayoutTransform is null)
        {
            Scale = scale;
            Avalonia.Controls.Maui.SkiaSharp.Views.Controls.SKCanvasViewControl.SetContentScale(frame, scale);
            frame.LayoutTransform = new AMatrix(scale, scale);
        }
        var now = Display;
        if (now == _told) return;
        _told = now;
        DisplayChanged?.Invoke(null, new(now));
    }

    /// <summary>Where a view stands in the window, in pixels; empty when it does not show.</summary>
    public static SKRect PlaceOf(IView view)
    {
        if (view.Handler?.PlatformView is not Control { IsEffectivelyVisible: true, Bounds.Width: > 0 } control || _root is not { } root
            || control.TranslatePoint(default, root) is not { } at) return SKRect.Empty;
        var density = Density;
        return SKRect.Create((float)(at.X * density), (float)(at.Y * density), (float)(control.Bounds.Width * density), (float)(control.Bounds.Height * density));
    }

    /// <summary>Shows one of the system's file dialogs over the window.</summary>
    public static Task<T> AskAsync<T>(Func<IStorageProvider, Task<T>> ask) => MainThread.InvokeOnMainThreadAsync(async () =>
    {
        try { return await ask(_window?.StorageProvider ?? throw new InvalidOperationException("PKForge has to be on screen to pick a file.")); }
        // A name typed into the dialog can be of nothing at all.
        catch (ArgumentException error) { throw new NoPickerException(error, "There is nothing by that name. Choose it in the list instead of typing it."); }
    });

    public const string NoDialog = "This computer has no file dialog PKForge can open. On Linux, install GTK 3 or a desktop portal.";

    public static void Minimize() { if (_window is { } window) window.WindowState = WindowState.Minimized; }

    private static WindowState _before = WindowState.Normal;

    public static void ToggleFullScreen()
    {
        if (_window is not { } window) return;
        if (window.WindowState == WindowState.FullScreen) window.WindowState = _before;
        else { _before = window.WindowState; window.WindowState = WindowState.FullScreen; }
    }
}

/// <summary>The window's size and state, from one start to the next.</summary>
internal static class WindowPlace
{
    private const string WidthKey = "window_width", HeightKey = "window_height", StateKey = "window_state";

    public static void Restore(Window window)
    {
        var (width, height) = First(window);
        window.Width = Math.Clamp(Preferences.Default.Get(WidthKey, width), 640, 8000);
        window.Height = Math.Clamp(Preferences.Default.Get(HeightKey, height), 360, 8000);
        window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        if (Enum.TryParse<WindowState>(Preferences.Default.Get(StateKey, ""), out var state) && state is WindowState.Maximized or WindowState.FullScreen) window.WindowState = state;
    }

    /// <summary>The first time: the largest that leaves room around it, at a size the pixel art likes (whole and half steps).</summary>
    private static (int Width, int Height) First(Window window)
    {
        if (window.Screens.Primary is not { } screen) return (1440, 810);
        var room = Math.Min(screen.WorkingArea.Width / screen.Scaling / DesktopWindow.ScreenWidth, screen.WorkingArea.Height / screen.Scaling / DesktopWindow.ScreenHeight) * 0.92;
        var step = Math.Clamp(Math.Floor(room * 2) / 2, 1, 4);
        return ((int)(DesktopWindow.ScreenWidth * step), (int)(DesktopWindow.ScreenHeight * step));
    }

    public static void Keep(Window window)
    {
        Preferences.Default.Set(StateKey, window.WindowState.ToString());
        if (window.WindowState != WindowState.Normal) return;
        Preferences.Default.Set(WidthKey, (int)window.ClientSize.Width);
        Preferences.Default.Set(HeightKey, (int)window.ClientSize.Height);
    }
}
