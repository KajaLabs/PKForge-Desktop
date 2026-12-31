using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using PKForge.App.Services;
using Window = Avalonia.Controls.Window;

namespace PKForge.App;

/// <summary>The keyboard as the handheld's buttons. A text field being typed in keeps its keys.</summary>
internal static class KeyboardPad
{
    private static readonly object Source = new();

    // By place on the keyboard: the same keys under the fingers on QWERTY, AZERTY or QWERTZ.
    internal static PadButton? ByPlace(PhysicalKey key) => key switch
    {
        PhysicalKey.ArrowUp => PadButton.Up,
        PhysicalKey.ArrowDown => PadButton.Down,
        PhysicalKey.ArrowLeft => PadButton.Left,
        PhysicalKey.ArrowRight => PadButton.Right,
        PhysicalKey.Enter or PhysicalKey.NumPadEnter or PhysicalKey.Space or PhysicalKey.X => PadButton.A,
        PhysicalKey.Escape or PhysicalKey.Backspace or PhysicalKey.Z => PadButton.B,
        PhysicalKey.S => PadButton.X,
        PhysicalKey.A => PadButton.Y,
        PhysicalKey.Q or PhysicalKey.PageUp => PadButton.L,
        PhysicalKey.W or PhysicalKey.PageDown => PadButton.R,
        PhysicalKey.Tab or PhysicalKey.F1 => PadButton.Start,
        PhysicalKey.E or PhysicalKey.ShiftRight => PadButton.Select,
        PhysicalKey.C => PadButton.R3,
        _ => null,
    };

    public static void Attach(Window window)
    {
        window.AddHandler(InputElement.KeyDownEvent, OnDown, RoutingStrategies.Tunnel);
        window.AddHandler(InputElement.KeyUpEvent, OnUp, RoutingStrategies.Tunnel);
    }

    private static void OnDown(object? sender, KeyEventArgs e)
    {
        var window = (Window)sender!;
        if (e.Key == Key.F11 || e.Key == Key.Enter && e.KeyModifiers == KeyModifiers.Alt)
        {
            DesktopWindow.ToggleFullScreen();
            e.Handled = true;
            return;
        }
        // A shortcut of the system's or of a field's (Ctrl+C) is no button.
        if ((e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0) return;
        if (window.FocusManager?.GetFocusedElement() is TextBox)
        {
            if (e.Key != Key.Escape) return;
            // Out of the field first: B then belongs to the window it is in.
            window.Focus();
        }
        if (StickWay(e.PhysicalKey) != default)
        {
            e.Handled = true;
            KeyPrompts.Use(keyboard: true);
            if (Stick.Add(e.PhysicalKey)) Steer();
            return;
        }
        var button = Of(e);
        if (button is not { } known) return;
        e.Handled = true;
        KeyPrompts.Use(keyboard: true);
        Pad.Main.Down((Source, e.PhysicalKey, e.Key), known);
    }

    private static void OnUp(object? sender, KeyEventArgs e)
    {
        if (Stick.Remove(e.PhysicalKey)) Steer();
        if (Of(e) is { } button) Pad.Main.Up((Source, e.PhysicalKey, e.Key), button);
    }

    // The right stick: I J K L, held.
    private static readonly HashSet<PhysicalKey> Stick = [];

    internal static (int X, int Y) StickWay(PhysicalKey key) => key switch
    {
        PhysicalKey.I => (0, -1), PhysicalKey.K => (0, 1), PhysicalKey.J => (-1, 0), PhysicalKey.L => (1, 0), _ => default,
    };

    private static void Steer() => IPlatformApplication.Current?.Services.GetService<GamepadRouter>()?
        .DispatchStick(0, 0, Stick.Sum(k => StickWay(k).X), Stick.Sum(k => StickWay(k).Y));

    /// <summary>The window went behind another: no key is held in it any more.</summary>
    public static void LetGo()
    {
        if (Stick.Count == 0) return;
        Stick.Clear();
        Steer();
    }

    // Some remote desktops send no place: the letter it types then.
    private static PadButton? Of(KeyEventArgs e) => e.PhysicalKey != PhysicalKey.None ? ByPlace(e.PhysicalKey)
        : Enum.TryParse<PhysicalKey>(e.Key switch { Key.Up => "ArrowUp", Key.Down => "ArrowDown", Key.Left => "ArrowLeft", Key.Right => "ArrowRight",
            Key.Back => "Backspace", Key.RightShift => "ShiftRight", var key => key.ToString() }, out var place) ? ByPlace(place) : null;
}
