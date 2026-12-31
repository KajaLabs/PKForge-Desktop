using System.Diagnostics;
using Avalonia.Controls;

namespace PKForge.App.Services;

/// <summary>
/// A loop that runs once per frame of the window, on the UI thread. Motion stepped from it lands on every
/// frame, and the step is told the real time since the last one.
/// </summary>
public sealed class VsyncLoop(Func<float, bool> step) : IDisposable
{
    private readonly Stopwatch _clock = new();
    private double _last;
    private bool _posted;

    public bool IsRunning { get; private set; }

    /// <summary>Starts the loop (from the UI thread); nothing happens if it already runs.</summary>
    public void Start()
    {
        if (IsRunning) return;
        IsRunning = true;
        _clock.Restart();
        _last = 0;
        Post();
    }

    /// <summary>Stops the loop (from the UI thread): no further step runs.</summary>
    public void Stop() => IsRunning = false;

    public void Dispose() => Stop();

    private void Post()
    {
        // One callback per frame, even when a step stops and restarts the loop.
        if (_posted) return;
        _posted = true;
        if (DesktopWindow.Top is TopLevel top) top.RequestAnimationFrame(_ => Frame());
        else Avalonia.Threading.DispatcherTimer.RunOnce(Frame, TimeSpan.FromMilliseconds(16));
    }

    private void Frame()
    {
        _posted = false;
        if (!IsRunning) return;
        var now = _clock.Elapsed.TotalMilliseconds;
        var elapsed = _last == 0 ? 1000f / 60f : Math.Clamp((float)(now - _last), 0.1f, 50f);
        _last = now;
        bool more;
        try { more = step(elapsed); }
        catch (Exception error)
        {
            IsRunning = false;
            AppLog.Error("frame", "An animation step failed; it was stopped", error);
            return;
        }
        if (!IsRunning) return; // the step stopped it
        if (more) Post();
        else IsRunning = false;
    }
}
