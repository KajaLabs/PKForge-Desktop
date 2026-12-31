// The home-screen widgets are Android's: a computer has nowhere to put them. The shared pages still
// keep the last save opened and ask whether a widget is placed; the answers here are "none".
using PKForge.Domain;
using SkiaSharp;

namespace PKForge.App;

/// <summary>A painted widget.</summary>
public sealed class WidgetPicture(IReadOnlyList<SKBitmap> frames, int intervalMs, string description) : IDisposable
{
    public IReadOnlyList<SKBitmap> Frames { get; } = frames;
    public int IntervalMs { get; } = intervalMs;
    public string Description { get; } = description;
    public void Dispose() { foreach (var frame in Frames) frame.Dispose(); }
    internal static WidgetPicture None => new([], 0, "");
}

public sealed record LastSave(string DocumentId, string Name);

public static class HomeWidgetStore
{
    public static HomeWidgetSettings Settings { get; private set; } = new();
    public static void Save(HomeWidgetSettings settings) => Settings = settings;
    public static Dictionary<string, EggWidgetSnapshot> Eggs { get; } = [];
    public static LastSave? Last => null;
}

public static class HomeWidgets
{
    public const string OpenExtra = "pkforge.open";
    public static bool HasAny(HomeWidgetKind kind) => false;
    public static HomeWidgetSizeHint? PlacedLayout(WidgetSlot slot) => null;
    public static void Refresh(WidgetSlot slot) { }
    public static Task CaptureOpenSaveAsync() => Task.CompletedTask;
    public static Task SetPartnerAsync(PartnerChoice? partner) => Task.CompletedTask;
    public static PartnerChoice? PartnerFrom(byte[] data, string? format, string origin, Guid? bankId, string? documentId) => null;
    public static bool RequestPin(WidgetSlot slot, HomeWidgetSizeHint? layout) => false;
    public static Task<WidgetPicture> RenderAsync(Android.Content.Context context, HomeWidgetKind kind, HomeWidgetSizeHint size, int width, int height, HomeWidgetSettings settings, bool live) =>
        Task.FromResult(WidgetPicture.None);
    public static WidgetPicture RenderPark(Android.Content.Context context, HomeWidgetSizeHint size, int width, int height) => WidgetPicture.None;
}

public static class PokeparkWidgetPublisher
{
    public static bool HasActiveWidgets() => false;
    public static bool HasActive(Type provider) => false;
    public static Task RefreshAsync(TimeSpan spriteWait, bool always = false) => Task.CompletedTask;
    internal static ParkWidgetSnapshot? Read(Android.Content.Context context) => null;
}

public static class LiveParkWidget
{
    public static WidgetPicture Render(Android.Content.Context context, ParkWidgetSize size, int width, int height, long budget, DateTime local) => WidgetPicture.None;
}

public sealed class LiveParkWidgetProvider;
public sealed class PokeparkWidgetProvider;
