using PKForge.Chrome;
using SkiaSharp;

namespace PKForge.App;

/// <summary>The desktop version's logo in the current color scheme, one pixel to each of its own (tools/desktop-logo.py draws it).</summary>
internal static class DesktopLogo
{
    public const string Port = "Desktop port by KajaLabs", Site = "github.com/KajaLabs";

    private static readonly Dictionary<string, SKImage?> Read = new(StringComparer.Ordinal);

    /// <summary>The monitor.</summary>
    public static SKImage? Mark => Of("");
    /// <summary>The monitor, PKForge and DESKTOP beside it.</summary>
    public static SKImage? Wide => Of("-wide");
    /// <summary>DESKTOP on its plate.</summary>
    public static SKImage? Tag => Of("-tag");

    private static SKImage? Of(string part)
    {
        var name = ColorTheme.Current.Id + part;
        if (Read.TryGetValue(name, out var kept)) return kept;
        var folder = Path.Combine(DesktopPaths.Assets, "ui", "logo", "desktop");
        var file = Path.Combine(folder, name + ".png");
        // A scheme with no logo of its own wears the first one.
        if (!File.Exists(file)) file = Path.Combine(folder, "default" + part + ".png");
        return Read[name] = File.Exists(file) ? SKImage.FromEncodedData(file) : null;
    }
}
