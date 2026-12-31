using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PKForge.App.Services;
using Window = Avalonia.Controls.Window;

namespace PKForge.App;

/// <summary>
/// The mouse's way back, on every screen: its side button, and its right button wherever that opens nothing.
/// </summary>
internal static class MouseBack
{
    private static readonly object Source = new();

    /// <summary>What is under the mouse did something with the right button: it doesn't go back too.</summary>
    public static bool Taken { get; set; }

    // The canvases where the right button opens something: everywhere else it never reaches them, or it would press like the left one.
    private static readonly HashSet<string> Opens = new(StringComparer.Ordinal)
    {
        "BoxBrowserPage.Touch", "BankPage.Touch", "BoxOverview.Touch", "HomePage.Touch", "SaveLibraryPage.Touch", "RestorePoints.Touch", "RestoreAsk.Touch",
    };

    public static bool Reaches(string area) => Opens.Contains(area) || area.EndsWith("Overlay.Touch", StringComparison.Ordinal);

    public static void Attach(Window window)
    {
        window.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            Taken = false;
            if (e.GetCurrentPoint(window).Properties.PointerUpdateKind != PointerUpdateKind.XButton1Pressed) return;
            e.Handled = true;
            Go();
        }, RoutingStrategies.Tunnel);
        window.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            if (Taken || e.GetCurrentPoint(window).Properties.PointerUpdateKind != PointerUpdateKind.RightButtonPressed) return;
            // A field has its own menu there: copy, paste.
            if ((e.Source as Visual)?.FindAncestorOfType<TextBox>(includeSelf: true) is not null) return;
            e.Handled = true;
            Go();
        }, RoutingStrategies.Bubble);
    }

    private static void Go()
    {
        // B opens Home's menu; from a mouse that would come as a surprise.
        if (IPlatformApplication.Current?.Services.GetService<GamepadRouter>()?.AtHome == true) return;
        Pad.Main.Down(Source, PadButton.B);
        Pad.Main.Up(Source, PadButton.B);
    }
}
