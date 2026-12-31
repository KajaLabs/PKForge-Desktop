#if DEBUG
using Avalonia.Threading;
using SDL;
using static SDL.SDL3;

namespace PKForge.App;

/// <summary>
/// For testing without a controller at hand: with PKFORGE_VIRTUAL_PAD set to a file, a virtual Xbox pad is
/// plugged in while the file is there, and plays the file's lines ("a", "down", "rx 1", "wait 300").
/// </summary>
internal static class VirtualPad
{
    private static readonly string[] Names = ["a", "b", "x", "y", "back", "guide", "start", "l3", "r3", "l", "r", "up", "down", "left", "right"];
    private static SDL_JoystickID _id;
    private static unsafe SDL_Joystick* _stick;

    public static async void Start()
    {
        if (Environment.GetEnvironmentVariable("PKFORGE_VIRTUAL_PAD") is not { Length: > 0 } path) return;
        while (true)
        {
            await Task.Delay(100);
            if (!File.Exists(path)) { Unplug(); continue; }
            var lines = await File.ReadAllLinesAsync(path);
            if (lines.Length == 0) { Plug(); continue; }
            File.WriteAllText(path, "");
            Plug();
            await Task.Delay(700);
            foreach (var line in lines)
            {
                var parts = line.Split(' ');
                if (parts[0] == "wait") { await Task.Delay(int.Parse(parts[1])); continue; }
                if (parts[0] is "lx" or "ly" or "rx" or "ry") { Axis(Array.IndexOf(["lx", "ly", "rx", "ry"], parts[0]), float.Parse(parts[1])); continue; }
                Button(Array.IndexOf(Names, parts[0]), true);
                await Task.Delay(parts.Length > 1 ? int.Parse(parts[1]) : 60);
                Button(Array.IndexOf(Names, parts[0]), false);
                await Task.Delay(120);
            }
        }
    }

    private static unsafe void Plug()
    {
        if (_stick is not null) return;
        SDL_VirtualJoystickDesc desc = default;
        desc.version = (uint)sizeof(SDL_VirtualJoystickDesc);
        desc.type = (ushort)SDL_JoystickType.SDL_JOYSTICK_TYPE_GAMEPAD;
        (desc.vendor_id, desc.product_id, desc.naxes, desc.nbuttons) = (0x045e, 0x028e, 6, 15);
        _id = SDL_AttachVirtualJoystick(&desc);
        _stick = SDL_OpenJoystick(_id);
        Services.AppLog.Info("pad", $"Virtual pad: {_id} {SDL_GetError()}");
    }

    private static unsafe void Unplug()
    {
        if (_stick is null) return;
        SDL_CloseJoystick(_stick);
        SDL_DetachVirtualJoystick(_id);
        _stick = null;
    }

    private static unsafe void Button(int at, bool down) => SDL_SetJoystickVirtualButton(_stick, at, down);
    private static unsafe void Axis(int at, float value) => SDL_SetJoystickVirtualAxis(_stick, at, (short)(value * 32767));
}
#endif
