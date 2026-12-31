using System;
using Avalonia.Threading;
using Microsoft.Maui.Animations;

namespace Avalonia.Controls.Maui.Animations;

/// <summary>
/// An Avalonia-based implementation of <see cref="ITicker"/> that uses <see cref="DispatcherTimer"/>
/// to ensure animation callbacks run on the UI thread.
/// </summary>
public class AvaloniaTicker : Ticker
{
    private DispatcherTimer? _timer;

    /// <inheritdoc/>
    public override bool IsRunning => _timer != null;

    /// <inheritdoc/>
    public override void Start()
    {
        // PKForge Desktop: an animation can be asked for from any thread. A timer made there would belong to that
        // thread's dispatcher, which never runs, and no animation would ever move again.
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(Start, DispatcherPriority.Render);
            return;
        }
        if (_timer != null)
            return;

        _timer = new DispatcherTimer(DispatcherPriority.Render, Dispatcher.UIThread)
        {
            Interval = TimeSpan.FromMilliseconds(1000.0 / MaxFps)
        };

        _timer.Tick += OnTimerTick;
        _timer.Start();
    }

    /// <inheritdoc/>
    public override void Stop()
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(Stop, DispatcherPriority.Render);
            return;
        }
        if (_timer == null)
            return;

        _timer.Stop();
        _timer.Tick -= OnTimerTick;
        _timer = null;
    }

    private void OnTimerTick(object? sender, EventArgs e) =>
        Fire?.Invoke();
}
