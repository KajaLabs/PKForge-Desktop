using System.Runtime.InteropServices;
using Avalonia.Threading;
using PKForge.App.Services;
using SDL;
using static SDL.SDL3;

namespace PKForge.App;

/// <summary>
/// The controllers, through SDL, which knows the layout of nearly all of them (Xbox, PlayStation, Switch,
/// Steam Deck...). They come and go while PKForge runs, and only speak to it while its window is in front.
/// </summary>
internal static unsafe class Gamepads
{
    private const float DeadZone = 0.25f, StickStep = 0.5f;

    private sealed class Known(SDL_JoystickID id, nint pad)
    {
        public SDL_JoystickID Id => id;
        public SDL_Gamepad* Handle => (SDL_Gamepad*)pad;
        public readonly Dictionary<SDL_GamepadButton, PadButton> Buttons = [];
        public readonly HashSet<object> Held = [];
        public PadButton? StickWay;
    }

    private static readonly List<Known> Pads = [];
    private static DispatcherTimer? _timer;
    private static Known? _last;
    private static bool _sticksMoved, _ready;

    /// <summary>A controller is plugged in or paired.</summary>
    public static bool Any
    {
        get
        {
            Ready();
            return Pads.Count > 0;
        }
    }

    public static bool Front { get; set; } = true;

    private static void Ready()
    {
        if (_ready) return;
        _ready = true;
        try
        {
            SDL_SetHint(SDL_HINT_NO_SIGNAL_HANDLERS, "1"u8);
            // SDL has no window of its own here, and would take that for being in the background.
            SDL_SetHint(SDL_HINT_JOYSTICK_ALLOW_BACKGROUND_EVENTS, "1"u8);
            // Windows needs a loop of SDL's own to hear of controllers without a window.
            SDL_SetHint("SDL_JOYSTICK_THREAD"u8, "1"u8);
            if (!SDL_InitSubSystem(SDL_InitFlags.SDL_INIT_GAMEPAD)) { AppLog.Warn("pad", $"No controllers: {SDL_GetError()}"); return; }
            Look();
        }
        catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException) { AppLog.Error("pad", "SDL is not there: no controllers", error); }
    }

    public static void Start()
    {
        Ready();
        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(8), DispatcherPriority.Input, (_, _) => Tick());
        _timer.Start();
    }

    private static int _untilLook;

    private static void Tick()
    {
        if (SDL_WasInit(SDL_InitFlags.SDL_INIT_GAMEPAD) != 0)
        {
            SDL_Event e;
            while (SDL_PollEvent(&e)) { }
            if (--_untilLook <= 0) { _untilLook = 60; Look(); }
            var (stick, read) = (default((float, float, float, float)), false);
            foreach (var pad in Pads.ToArray())
            {
                if (!Front) { Drop(pad); continue; }
                Buttons(pad);
                var sticks = Sticks(pad);
                if (sticks != default)
                {
                    (stick, _last) = (sticks, pad);
                    KeyPrompts.Use(keyboard: false);
                }
                read |= sticks != default;
            }
            if (Front) Steer(stick, read);
        }
        Pad.Main.Tick();
    }

    /// <summary>Which controllers are there now.</summary>
    private static void Look()
    {
        using var ids = SDL_GetGamepads();
        var here = new HashSet<SDL_JoystickID>();
        for (var i = 0; ids is not null && i < ids.Count; i++) here.Add(ids[i]);
        foreach (var gone in Pads.Where(p => !here.Contains(p.Id)).ToList())
        {
            AppLog.Info("pad", "A controller left");
            Drop(gone);
            SDL_CloseGamepad(gone.Handle);
            Pads.Remove(gone);
            if (_last == gone) _last = null;
            if (Pads.Count == 0) KeyPrompts.Use(keyboard: true);
        }
        foreach (var id in here.Where(id => Pads.All(p => p.Id != id)))
        {
            var handle = SDL_OpenGamepad(id);
            if (handle is null) continue;
            var pad = new Known(id, (nint)handle);
            foreach (var button in new[] { SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH, SDL_GamepadButton.SDL_GAMEPAD_BUTTON_EAST, SDL_GamepadButton.SDL_GAMEPAD_BUTTON_WEST, SDL_GamepadButton.SDL_GAMEPAD_BUTTON_NORTH })
                pad.Buttons[button] = Face(button, SDL_GetGamepadButtonLabel(handle, button));
            AppLog.Info("pad", $"Controller: {SDL_GetGamepadName(handle)} ({SDL_GetGamepadType(handle)})");
            Pads.Add(pad);
        }
    }

    /// <summary>What is written on the button decides: A is A on an Xbox pad (below) and on a Switch one (right). ✕ is A, ○ is B.</summary>
    internal static PadButton Face(SDL_GamepadButton at, SDL_GamepadButtonLabel label) => label switch
    {
        SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_A or SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_CROSS => PadButton.A,
        SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_B or SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_CIRCLE => PadButton.B,
        SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_X or SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_SQUARE => PadButton.X,
        SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_Y or SDL_GamepadButtonLabel.SDL_GAMEPAD_BUTTON_LABEL_TRIANGLE => PadButton.Y,
        _ => at switch
        {
            SDL_GamepadButton.SDL_GAMEPAD_BUTTON_SOUTH => PadButton.A,
            SDL_GamepadButton.SDL_GAMEPAD_BUTTON_EAST => PadButton.B,
            SDL_GamepadButton.SDL_GAMEPAD_BUTTON_WEST => PadButton.X,
            _ => PadButton.Y,
        },
    };

    private static readonly (SDL_GamepadButton At, PadButton Button)[] Rest =
    [
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_UP, PadButton.Up), (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_DOWN, PadButton.Down),
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_LEFT, PadButton.Left), (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_DPAD_RIGHT, PadButton.Right),
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_LEFT_SHOULDER, PadButton.L), (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_SHOULDER, PadButton.R),
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_START, PadButton.Start), (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_BACK, PadButton.Select),
        (SDL_GamepadButton.SDL_GAMEPAD_BUTTON_RIGHT_STICK, PadButton.R3),
    ];

    private static void Buttons(Known pad)
    {
        foreach (var (at, button) in pad.Buttons.Select(b => (b.Key, b.Value)).Concat(Rest))
        {
            var source = (object)(pad, at);
            if (SDL_GetGamepadButton(pad.Handle, at))
            {
                if (!pad.Held.Add(source)) continue;
                _last = pad;
                KeyPrompts.Use(keyboard: false);
                Pad.Main.Down(source, button);
            }
            else if (pad.Held.Remove(source)) Pad.Main.Up(source, button);
        }
    }

    private static (float, float, float, float) Sticks(Known pad)
    {
        float Axis(SDL_GamepadAxis axis) => Past(SDL_GetGamepadAxis(pad.Handle, axis) / 32767f);
        return (Axis(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTX), Axis(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_LEFTY),
            Axis(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTX), Axis(SDL_GamepadAxis.SDL_GAMEPAD_AXIS_RIGHTY));
    }

    /// <summary>A stick past its dead zone, from 0: worn sticks drift.</summary>
    internal static float Past(float value)
    {
        var size = Math.Min(1, Math.Abs(value));
        return size <= DeadZone ? 0 : Math.Sign(value) * (size - DeadZone) / (1 - DeadZone);
    }

    /// <summary>The way the left stick points as a direction key; the one held stays until the other clearly leads.</summary>
    internal static PadButton? Way(float x, float y, PadButton? held)
    {
        var (h, v) = (Math.Abs(x), Math.Abs(y));
        var from = held is null ? StickStep : StickStep * 0.7f;
        if (Math.Max(h, v) < from) return null;
        var sideways = held is PadButton.Left or PadButton.Right ? h * 1.25f >= v : h > v * (held is null ? 1 : 1.25f);
        return sideways ? x < 0 ? PadButton.Left : PadButton.Right : y < 0 ? PadButton.Up : PadButton.Down;
    }

    private static readonly object Stick = new();
    private static PadButton? _way;

    private static void Steer((float Lx, float Ly, float Rx, float Ry) stick, bool read)
    {
        var router = IPlatformApplication.Current?.Services.GetService<GamepadRouter>();
        var taken = (read || _sticksMoved) && router?.DispatchStick(stick.Lx, stick.Ly, stick.Rx, stick.Ry) == true;
        _sticksMoved = read;
        // A screen that reads the sticks itself gets no steps from them.
        var way = taken ? null : Way(stick.Lx, stick.Ly, _way);
        if (way == _way) return;
        if (_way is { } was) Pad.Main.Up(Stick, was);
        _way = way;
        if (way is { } now) Pad.Main.Down(Stick, now);
    }

    private static void Drop(Known pad)
    {
        foreach (var held in pad.Held) Pad.Main.LetGo(held);
        pad.Held.Clear();
    }

    /// <summary>The window went behind another, or came back.</summary>
    public static void SetFront(bool front)
    {
        Front = front;
        if (front) return;
        Pad.Main.LetGo();
        KeyboardPad.LetGo();
        _way = null;
        if (_sticksMoved) IPlatformApplication.Current?.Services.GetService<GamepadRouter>()?.DispatchStick(0, 0, 0, 0);
        _sticksMoved = false;
    }

    /// <summary>A short rumble in the controller last used.</summary>
    public static void Rumble()
    {
        if (_last is { } pad) SDL_RumbleGamepad(pad.Handle, 0, 0x5000, 35);
    }

    /// <summary>The battery's level and whether it's plugged in; null on a computer without one.</summary>
    public static (double Level, bool Charging)? Battery()
    {
        try
        {
            int seconds, percent;
            var state = SDL_GetPowerInfo(&seconds, &percent);
            return percent < 0 || state is SDL_PowerState.SDL_POWERSTATE_NO_BATTERY or SDL_PowerState.SDL_POWERSTATE_UNKNOWN or SDL_PowerState.SDL_POWERSTATE_ERROR
                ? null : (percent / 100.0, state != SDL_PowerState.SDL_POWERSTATE_ON_BATTERY);
        }
        catch (DllNotFoundException) { return null; }
    }
}
