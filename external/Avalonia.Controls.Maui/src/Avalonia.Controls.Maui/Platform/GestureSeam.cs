using System.Runtime.CompilerServices;
using Microsoft.Maui;
using Microsoft.Maui.Handlers;

namespace Avalonia.Controls.Maui.Platform;

// PKForge Desktop: MAUI 11 lets a backend supply its own gesture manager; MAUI 10 has no such hook and
// its own one does nothing on plain net10.0. The manager is attached here instead, once per platform view.
internal interface IGesturePlatformManager : IDisposable { }

internal static class GestureSeam
{
    private static readonly ConditionalWeakTable<IViewHandler, AvaloniaGesturePlatformManager> Attached = new();
    private static bool _registered;

    public static void Register()
    {
        if (_registered) return;
        _registered = true;
        // This backend's handlers have a mapper of their own; the Avalonia views in MAUI's tree use MAUI's.
        Handlers.ViewHandler.ViewMapper.AppendToMapping<IView, IViewHandler>("PKForgeGestures", Attach);
        ViewHandler.ViewMapper.AppendToMapping<IView, IViewHandler>("PKForgeGestures", Attach);
    }

    private static void Attach(IViewHandler handler, IView view)
    {
        if (view is not Microsoft.Maui.Controls.View || handler.PlatformView is not Control platform) return;
        if (platform is LayoutPanel panel) panel.TakesTaps = () => ((Microsoft.Maui.Controls.View)view).GestureRecognizers.Count > 0;
        if (Attached.TryGetValue(handler, out var known))
        {
            if (known.IsFor(view, platform)) return;
            known.Dispose();
            Attached.Remove(handler);
        }
        Attached.Add(handler, new AvaloniaGesturePlatformManager(handler));
    }
}
