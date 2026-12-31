// Added for PKForge Desktop.
using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using PointerEventArgs = Avalonia.Input.PointerEventArgs;

namespace Avalonia.Controls.Maui.SkiaSharp.Views.Controls;

/// <summary>
/// The pointers of a canvas made for fingers. A mouse without a button down says nothing, as a finger in the
/// air; a finger that is taken away tells so; and the wheel drags the canvas, which knows how to scroll.
/// </summary>
internal sealed class CanvasPointers(Control owner, Func<bool> enabled, Func<bool> ignoresScale, Func<Func<SKTouchEventArgs, bool>?> action)
{
    private const long WheelId = long.MaxValue;
    // Farther than any canvas's own slop, in its units: from there on it is a drag.
    private const double WheelSlop = 11, WheelStep = 48;

    private readonly Dictionary<IPointer, SKMouseButton> _pressed = [];
    private DispatcherTimer? _wheelEnd;
    private Point _wheelAt;
    private bool _wheeling;

    private bool Tell(long id, SKTouchAction what, SKMouseButton button, SKTouchDeviceType device, Point at, bool contact)
    {
        var scale = ignoresScale() ? 1 : SKCanvasViewControl.ScalingOf(owner);
        var args = new SKTouchEventArgs(id, what, button, device, new SKPoint((float)(at.X * scale), (float)(at.Y * scale)), contact);
        return action()?.Invoke(args) == true || args.Handled;
    }

    private static SKTouchDeviceType Device(IPointer pointer) => pointer.Type switch
    {
        PointerType.Touch => SKTouchDeviceType.Touch,
        PointerType.Pen => SKTouchDeviceType.Pen,
        _ => SKTouchDeviceType.Mouse,
    };

    public void Pressed(PointerPressedEventArgs e)
    {
        // A second button of the same mouse is no second finger.
        if (!enabled() || _pressed.ContainsKey(e.Pointer)) return;
        EndWheel();
        var kind = e.GetCurrentPoint(owner).Properties.PointerUpdateKind;
        if (kind is PointerUpdateKind.XButton1Pressed or PointerUpdateKind.XButton2Pressed) return;
        var button = kind == PointerUpdateKind.RightButtonPressed ? SKMouseButton.Right : kind == PointerUpdateKind.MiddleButtonPressed ? SKMouseButton.Middle : SKMouseButton.Left;
        _pressed[e.Pointer] = button;
        if (!Tell(e.Pointer.Id, SKTouchAction.Pressed, button, Device(e.Pointer), e.GetPosition(owner), true)) { _pressed.Remove(e.Pointer); return; }
        e.Handled = true;
        e.Pointer.Capture(owner);
        // Keeps the recognizers of what is around it from taking a fast drag.
        e.PreventGestureRecognition();
    }

    public void Moved(PointerEventArgs e)
    {
        if (!_pressed.TryGetValue(e.Pointer, out var button)) return;
        if (Tell(e.Pointer.Id, SKTouchAction.Moved, button, Device(e.Pointer), e.GetPosition(owner), true)) e.Handled = true;
    }

    public void Released(PointerReleasedEventArgs e)
    {
        if (!_pressed.TryGetValue(e.Pointer, out var button)) return;
        var up = e.GetCurrentPoint(owner).Properties;
        // Another of the mouse's buttons: the one that began it is still down.
        if (e.Pointer.Type == PointerType.Mouse && (button == SKMouseButton.Left ? up.IsLeftButtonPressed : button == SKMouseButton.Right ? up.IsRightButtonPressed : up.IsMiddleButtonPressed)) return;
        _pressed.Remove(e.Pointer);
        if (Tell(e.Pointer.Id, SKTouchAction.Released, button, Device(e.Pointer), e.GetPosition(owner), false)) e.Handled = true;
    }

    public void Lost(IPointer pointer)
    {
        if (_pressed.Remove(pointer, out var button)) Tell(pointer.Id, SKTouchAction.Cancelled, button, Device(pointer), default, false);
    }

    public void LostAll()
    {
        EndWheel();
        foreach (var pointer in _pressed.Keys.ToArray()) Lost(pointer);
    }

    public void Wheel(PointerWheelEventArgs e)
    {
        if (!enabled() || _pressed.Count > 0 || e.Delta == default) return;
        // A page that scrolls itself keeps its wheel, the canvases in it included.
        for (var above = owner.GetVisualParent(); above is not null; above = above.GetVisualParent())
            if (above is ScrollViewer { IsEffectivelyEnabled: true } page && (page.Extent.Height > page.Viewport.Height + 1 || page.Extent.Width > page.Viewport.Width + 1)) return;
        var delta = e.KeyModifiers.HasFlag(KeyModifiers.Shift) && e.Delta.X == 0 ? new Vector(e.Delta.Y, 0) : e.Delta;
        if (!_wheeling)
        {
            _wheelAt = e.GetPosition(owner);
            if (!Tell(WheelId, SKTouchAction.Pressed, SKMouseButton.Middle, SKTouchDeviceType.Touch, _wheelAt, true)) return;
            _wheeling = true;
            var way = Math.Abs(delta.Y) >= Math.Abs(delta.X) ? new Vector(0, Math.Sign(delta.Y)) : new Vector(Math.Sign(delta.X), 0);
            _wheelAt += way * WheelSlop;
            Tell(WheelId, SKTouchAction.Moved, SKMouseButton.Middle, SKTouchDeviceType.Touch, _wheelAt, true);
        }
        _wheelAt += delta * WheelStep;
        Tell(WheelId, SKTouchAction.Moved, SKMouseButton.Middle, SKTouchDeviceType.Touch, _wheelAt, true);
        e.Handled = true;
        _wheelEnd ??= new DispatcherTimer(TimeSpan.FromMilliseconds(140), DispatcherPriority.Input, (_, _) => EndWheel());
        _wheelEnd.Stop();
        _wheelEnd.Start();
    }

    private void EndWheel()
    {
        _wheelEnd?.Stop();
        if (!_wheeling) return;
        _wheeling = false;
        // Resting before it lifts: it is let go, not thrown.
        Tell(WheelId, SKTouchAction.Moved, SKMouseButton.Middle, SKTouchDeviceType.Touch, _wheelAt, true);
        Tell(WheelId, SKTouchAction.Released, SKMouseButton.Middle, SKTouchDeviceType.Touch, _wheelAt, false);
    }
}
