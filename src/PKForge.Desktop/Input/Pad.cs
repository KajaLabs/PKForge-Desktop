using System.Diagnostics;
using PKForge.App.Services;

namespace PKForge.App;

/// <summary>
/// The one way in for every button, from the keyboard or a controller: a direction held steps again, and so
/// does a shoulder on a page of pages, at the handheld's own pace.
/// </summary>
internal sealed class Pad(Func<PadButton, bool> press, Action<PadButton> release, Func<bool> shouldersRepeat, Func<long> clock)
{
    private const int HoldMs = 320, RepeatMs = 80, ShoulderHoldMs = 380, ShoulderRepeatMs = 140;

    private readonly HashSet<(object Source, PadButton Button)> _down = [];
    private (PadButton Button, object Source, long At)? _next;

    public static bool IsDirection(PadButton button) => button is PadButton.Up or PadButton.Down or PadButton.Left or PadButton.Right;

    /// <summary>A key or a button went down. Told again while it is held, it does nothing more.</summary>
    /// <returns>Whether the screen took it.</returns>
    public bool Down(object source, PadButton button)
    {
        if (!_down.Add((source, button))) return true;
        var taken = press(button);
        // Taken by an answer that let everything go: it is not held any more.
        if (taken && _down.Contains((source, button)) && (IsDirection(button) || button is PadButton.L or PadButton.R))
            _next = (button, source, clock() + (IsDirection(button) ? HoldMs : ShoulderHoldMs));
        return taken;
    }

    public void Up(object source, PadButton button)
    {
        if (!_down.Remove((source, button))) return;
        if (_next is { } next && next.Button == button && next.Source.Equals(source)) _next = null;
        release(button);
    }

    /// <summary>Lets go of everything a source holds (it was unplugged), or of every source (the window is behind).</summary>
    public void LetGo(object? source = null)
    {
        foreach (var held in _down.Where(d => source is null || d.Source.Equals(source)).ToList()) Up(held.Source, held.Button);
    }

    /// <summary>Steps what is held. Called every few milliseconds.</summary>
    public void Tick()
    {
        if (_next is not { } next || clock() < next.At) return;
        var direction = IsDirection(next.Button);
        if (!direction && !shouldersRepeat() || !press(next.Button)) { _next = null; return; }
        if (_next is { } same && same == next) _next = next with { At = clock() + (direction ? RepeatMs : ShoulderRepeatMs) };
    }

    private static GamepadRouter? Router => IPlatformApplication.Current?.Services.GetService<GamepadRouter>();

    /// <summary>The app's own.</summary>
    public static Pad Main { get; } = new(
        button => Router?.Dispatch(button) == true,
        button => Router?.DispatchRelease(button),
        () => Router?.TopPagesWithShoulders == true,
        () => Stopwatch.GetTimestamp() * 1000 / Stopwatch.Frequency);
}
