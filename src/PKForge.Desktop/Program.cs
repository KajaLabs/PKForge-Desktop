using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Maui.Platform;
using Avalonia.Input;
using Avalonia.Interactivity;
using PKForge.App.Services;

namespace PKForge.App;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        // Two PKForges would write the same Bank and the same settings over each other.
        FileStream only;
        try { only = Alone(); }
        catch (IOException error) when (Taken(error))
        {
            if (OperatingSystem.IsWindows()) ShowTheOther();
            else Notice.Show("PKForge is already open.");
            return 1;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or TypeInitializationException)
        {
            Notice.Show($"PKForge can't write to its folder.\n\n{(error.InnerException ?? error).Message}");
            return 1;
        }
        using var alone = only;
        DesktopEssentials.Install();
        UiScaleSetting.AppliedLayoutFactor = UiScaleSetting.LayoutFactor;
        var app = AppBuilder.Configure<DesktopApp>().UsePlatformDetect();
        // For a window that stays black: a graphics driver that is too old, or a remote desktop.
        if (args.Contains("--software"))
            app = app.With(new Win32PlatformOptions { RenderingMode = [Win32RenderingMode.Software], CompositionMode = [Win32CompositionMode.RedirectionSurface] })
                .With(new X11PlatformOptions { RenderingMode = [X11RenderingMode.Software] });
        return app.StartWithClassicDesktopLifetime(args);
    }

    /// <summary>A second click on the icon brings the open PKForge to the front.</summary>
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static void ShowTheOther()
    {
        var self = Environment.ProcessId;
        foreach (var other in System.Diagnostics.Process.GetProcessesByName("PKForge"))
            using (other)
            {
                var window = other.MainWindowHandle;
                if (other.Id == self || window == 0) continue;
                const int restore = 9;
                if (IsIconic(window)) ShowWindow(window, restore);
                SetForegroundWindow(window);
                return;
            }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool IsIconic(nint window);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool ShowWindow(nint window, int how);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint window);

    private static FileStream Alone() =>
        new(Path.Combine(DesktopPaths.Data, "pkforge.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);

    /// <summary>Another PKForge holds the file, and nothing else is wrong with it.</summary>
    internal static bool Taken(IOException error) => (error.HResult & 0xFFFF) ==
        // A sharing violation; elsewhere the system says it would have to wait for the lock.
        (OperatingSystem.IsWindows() ? 32 : OperatingSystem.IsMacOS() ? 35 : 11);
}

/// <summary>Starts MAUI in Avalonia's window and joins the keyboard, the mouse and the controllers to it.</summary>
internal sealed class DesktopApp : MauiAvaloniaApplication
{
    protected override MauiApp CreateMauiApp()
    {
        var app = MauiProgram.CreateMauiApp();
        // The backend put some of its own in as it was set up.
        DesktopEssentials.Install();
        return app;
    }

    public override void Initialize()
    {
        Styles.Add(new Avalonia.Themes.Fluent.FluentTheme());
        RequestedThemeVariant = Avalonia.Styling.ThemeVariant.Dark;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        // Home appears while its window is being made, and the setup goes over it at once.
        MauiAvaloniaWindow.Created += DesktopWindow.Adopt;
        base.OnFrameworkInitializationCompleted();
        if (ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime { MainWindow: MauiAvaloniaWindow window } desktop) return;
        desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;
        window.Title = "PKForge";
        DesktopWindow.Place();
        KeyboardPad.Attach(window);
        MouseBack.Attach(window);
        Hover.Attach(window);
        window.AddHandler(InputElement.PointerPressedEvent, (_, _) => MenuSounds.Pressed(null), RoutingStrategies.Tunnel, handledEventsToo: true);
        window.Activated += (_, _) => Gamepads.SetFront(true);
        window.Deactivated += (_, _) => Gamepads.SetFront(false);
        window.Closing += (_, _) => (IPlatformApplication.Current?.Services.GetService<Domain.ISecondaryDisplayHost>() as DesktopSecondScreen)?.Leave();
        Gamepads.Start();
#if DEBUG
        VirtualPad.Start();
#endif
        // What fails behind a click or a key is told and logged, as on the painted pages; it doesn't take PKForge down.
        Avalonia.Threading.Dispatcher.UIThread.UnhandledException += (_, e) =>
        {
            if (e.Exception is OutOfMemoryException) return;
            Views.TouchGuard.Failed("ui", "Something", e.Exception);
            e.Handled = true;
        };
    }
}
