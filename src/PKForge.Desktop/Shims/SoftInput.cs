namespace PKForge.App;

/// <summary>MAUI's calls for the on-screen keyboard, which throw off its platforms: a computer has a real one.</summary>
internal static class SoftInput
{
    public static bool IsSoftInputShowing(this InputView field) => false;
    public static Task<bool> HideSoftInputAsync(this InputView field, CancellationToken token) => Task.FromResult(true);
    public static Task<bool> ShowSoftInputAsync(this InputView field, CancellationToken token) => Task.FromResult(true);
}
