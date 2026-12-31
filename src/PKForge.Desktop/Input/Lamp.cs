using PKForge.App.Views;
using SkiaSharp;

namespace PKForge.App;

/// <summary>Paints the plate the mouse is on lit, for a page that isn't a <see cref="TouchBoard"/>.</summary>
internal sealed class Lamp
{
    private (SKRect Where, int How) _hot;
    private bool _claimed;
    // Nothing painted it lit: it is lit from above instead.
    private SKRect _unclaimed;
    private List<SKPath> _drawn = [];
    private readonly Dictionary<object, List<SKPath>> _parts = [];

    /// <summary>A picture begins.</summary>
    public void Begin() => (_drawn, _claimed) = ([], false);

    public ChipArt Hear(ChipArt a)
    {
        (a.Plates, a.Hot) = (_drawn, Lit);
        return a;
    }

    /// <summary>A part that is kept is painted again.</summary>
    public void Hear(ChipArt a, object part) => (a.Plates, a.Hot) = (_parts[part] = [], Lit);

    /// <summary>For the key of a part that is kept: another one while the mouse is on something of it.</summary>
    public object? Hue(object part)
    {
        if (_hot.How == 0 || !_parts.TryGetValue(part, out var plates) || !plates.Exists(p => Outlines.Same(p.Bounds, _hot.Where))) return null;
        _claimed = true;
        return _hot;
    }

    /// <summary>A part that is kept was laid down.</summary>
    public void Lay(object part, ChipArt? over = null)
    {
        if (_parts.TryGetValue(part, out var plates)) (over?.Plates ?? _drawn).AddRange(plates);
    }

    public void End()
    {
        if (_hot.How > 0 && !_claimed) _unclaimed = _hot.Where;
    }

    private int Lit(SKRect plate)
    {
        if (_hot.How == 0 || !Outlines.Same(plate, _hot.Where)) return 0;
        _claimed = true;
        return _hot.How;
    }

    /// <summary>What to light for a place.</summary>
    /// <param name="toPixels">From the page's units to the canvas's.</param>
    public HoverSpot Spot(SKPath place, SKMatrix toPixels)
    {
        var shape = Outlines.Fit(place, _drawn, out var whole);
        var where = shape.Bounds;
        if (!whole || Outlines.Same(where, _unclaimed))
        {
            shape.Transform(toPixels);
            return new(shape);
        }
        shape.Dispose();
        return new(null) { Key = where, Paint = how => { if (how > 0 || Outlines.Same(where, _hot.Where)) _hot = (where, how); } };
    }
}
