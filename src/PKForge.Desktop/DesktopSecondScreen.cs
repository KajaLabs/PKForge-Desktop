using Avalonia.Controls;
using Avalonia.Controls.Maui.Platform;
using PKForge.App.Services;
using PKForge.App.Views;
using PKForge.Domain;
using Window = Avalonia.Controls.Window;

namespace PKForge.App;

/// <summary>
/// The handheld's lower screen as a window of its own, to put beside the main one or on another monitor.
/// Off until it is asked for in the settings; closing it turns it off.
/// </summary>
public sealed class DesktopSecondScreen(IServiceProvider services) : ISecondaryDisplayHost
{
    // The Thor's lower panel, in the pages' units.
    private const double Width = 620, Height = 540;

    private Window? _window;
    private SecondScreenBoxPage? _page;
    private bool _closing;

    public bool IsAvailable => SecondScreenMode.Allowed;
    // A window can stand anywhere: no hint may say "the lower screen".
    public ScreenArrangement Arrangement => ScreenArrangement.Unknown;

    public void ShowSoon() => Avalonia.Threading.Dispatcher.UIThread.Post(() => _ = ShowAsync(), Avalonia.Threading.DispatcherPriority.Background);

    public ValueTask ShowAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (_window is not null || !IsAvailable || DesktopWindow.Top is not { } main) return ValueTask.CompletedTask;
        var page = services.GetRequiredService<SecondScreenBoxPage>();
        try
        {
            var view = (Control)Microsoft.Maui.Platform.ElementExtensions.ToPlatform(page, new MauiContext(services));
            var frame = new LayoutTransformControl { Child = view };
            DesktopWindow.Crisp(frame);
            var window = new Window
            {
                Title = "PKForge - second screen", Content = frame, Icon = main.Icon, Background = Avalonia.Media.Brushes.Black,
                Width = 620, Height = 540, MinWidth = 310, MinHeight = 270, WindowStartupLocation = WindowStartupLocation.Manual, ShowActivated = false,
            };
            window.PropertyChanged += (_, change) =>
            {
                if (change.Property != TopLevel.ClientSizeProperty || window.ClientSize is not { Width: > 0, Height: > 0 } size) return;
                var scale = Math.Min(size.Width / Width, size.Height / Height);
                Avalonia.Controls.Maui.SkiaSharp.Views.Controls.SKCanvasViewControl.SetContentScale(frame, scale);
                frame.LayoutTransform = new Avalonia.Media.ScaleTransform(scale, scale);
            };
            // Beside the main window where there is room, else over its corner.
            var (at, wide) = (main.Position, (int)(main.Bounds.Width * main.RenderScaling));
            var screen = main.Screens.ScreenFromWindow(main)?.WorkingArea;
            var right = at.X + wide + 8;
            if (screen is { } room && right + 620 * main.RenderScaling > room.Right) right = (int)Math.Max(room.X, room.Right - 620 * main.RenderScaling);
            window.Position = new(right, at.Y);
            KeyboardPad.Attach(window);
            MouseBack.Attach(window);
            window.Closed += (_, _) =>
            {
                Forget();
                // The player closed it: it stays closed at the next start.
                if (!_closing) SecondScreenMode.SetUserOff(true);
            };
            (_window, _page) = (window, page);
            window.Show(main);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            page.Cleanup();
            (_window, _page) = (null, null);
            SecondScreenMode.DisableForSession("its window could not be shown", error);
        }
        return ValueTask.CompletedTask;
    }

    public ValueTask ShowPokeparkJournalAsync(CancellationToken cancellationToken = default)
    {
        if (_page is { } page) _ = page.RefreshPokeparkJournalAsync(cancellationToken);
        return ValueTask.CompletedTask;
    }

    public ValueTask DismissAsync(CancellationToken cancellationToken = default)
    {
        if (_window is not { } window) return ValueTask.CompletedTask;
        _closing = true;
        try { window.Close(); }
        finally { _closing = false; }
        return ValueTask.CompletedTask;
    }

    /// <summary>PKForge is closing: the window goes, the setting stays.</summary>
    public void Leave() => _closing = true;

    private void Forget()
    {
        _page?.Cleanup();
        (_window, _page) = (null, null);
    }
}
