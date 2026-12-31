using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Point = Avalonia.Point;

namespace PKForge.App;

/// <summary>A tap, or a hold, on a native view: the left button or a finger; the right button is a hold at once.</summary>
internal static class PointerPress
{
    private const double Slop = 8;

    public static void Attach(View view, Action<bool> onPress, Action onTap, Action onHold)
    {
        view.HandlerChanged += (_, _) =>
        {
            if (view.Handler?.PlatformView is not Control control) return;
            Hover.Follow(control);
            IPointer? finger = null;
            var (pressing, press, down) = (false, 0, default(Point));
            void LetGo()
            {
                if (pressing) onPress(false);
                pressing = false;
            }
            control.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
            {
                if (finger is not null) return;
                e.Handled = true;
                if (e.GetCurrentPoint(control).Properties.IsRightButtonPressed) { onHold(); return; }
                (finger, down, pressing) = (e.Pointer, e.GetPosition(control), true);
                var mine = ++press;
                onPress(true);
                DispatcherTimer.RunOnce(() =>
                {
                    if (mine != press || !pressing) return;
                    LetGo();
                    onHold();
                }, TimeSpan.FromMilliseconds(450));
            }, RoutingStrategies.Bubble);
            control.AddHandler(InputElement.PointerMovedEvent, (_, e) =>
            {
                if (e.Pointer == finger && Math.Max(Math.Abs(e.GetPosition(control).X - down.X), Math.Abs(e.GetPosition(control).Y - down.Y)) > Slop) LetGo();
            }, RoutingStrategies.Bubble, handledEventsToo: true);
            control.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
            {
                if (e.Pointer != finger) return;
                (finger, press) = (null, press + 1);
                var tapped = pressing;
                LetGo();
                e.Handled = true;
                if (tapped) onTap();
            }, RoutingStrategies.Bubble, handledEventsToo: true);
            control.AddHandler(InputElement.PointerCaptureLostEvent, (_, e) =>
            {
                if (e.Pointer != finger) return;
                (finger, press) = (null, press + 1);
                LetGo();
            }, RoutingStrategies.Bubble, handledEventsToo: true);
        };
    }
}
