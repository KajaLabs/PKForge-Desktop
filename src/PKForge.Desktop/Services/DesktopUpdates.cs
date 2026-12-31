using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using PKForge.App.Services;
using PKForge.Domain;

namespace PKForge.App;

/// <summary>
/// The updates of the desktop version. They come from the repository that built this copy
/// (.github/workflows/desktop.yml), which rebuilds it from each release of PKForge; a copy built by hand has none.
/// </summary>
internal sealed class DesktopUpdates(string repository, string installed, HttpClient http)
{
    private static readonly HttpClient Shared = new(new SocketsHttpHandler { ConnectTimeout = TimeSpan.FromSeconds(15) }) { Timeout = TimeSpan.FromMinutes(30) };

    public static DesktopUpdates Current { get; } = new(
        typeof(DesktopUpdates).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(m => m.Key == "UpdateRepository")?.Value ?? "",
        AppInfo.Current.VersionString, Shared);

    private readonly Dictionary<string, string> _sums = new(StringComparer.Ordinal);

    /// <summary>The installer's own folder is around the program's: this copy was installed, and can be updated in place.</summary>
    public static bool Installed => OperatingSystem.IsWindows() && File.Exists(Path.Combine(AppContext.BaseDirectory, "..", "Uninstall.exe"));

    /// <summary>How the name of this computer's package ends.</summary>
    internal static string Package =>
        OperatingSystem.IsWindows() ? "-setup.exe"
        : OperatingSystem.IsMacOS() ? RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "-osx-arm64.tar.gz" : "-osx-x64.tar.gz"
        : "-linux-x64.tar.gz";

    public async Task<AppUpdateCheck> CheckAsync(CancellationToken cancel)
    {
        if (repository.Length == 0) return new(false, null, "This copy was built by hand, so it doesn't look for updates.");
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        using var request = Ask($"https://api.github.com/repos/{repository}/releases/latest");
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await http.SendAsync(request, timeout.Token).ConfigureAwait(false);
        // Nothing is published there yet.
        if (response.StatusCode == HttpStatusCode.NotFound) return UpToDate;
        response.EnsureSuccessStatusCode();
        return Read(await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false), Package);
    }

    private AppUpdateCheck UpToDate => new(false, null, $"PKForge Desktop {installed} is up to date.");

    internal AppUpdateCheck Read(string release, string package)
    {
        using var document = JsonDocument.Parse(release);
        var root = document.RootElement;
        if (Text(root, "tag_name") is not { Length: > 0 } version || !AppUpdateRules.IsNewerVersion(installed, version)) return UpToDate;
        var page = $"https://github.com/{repository}/releases/tag/{version}";
        foreach (var asset in root.TryGetProperty("assets", out var assets) ? assets.EnumerateArray() : default)
        {
            if (Text(asset, "name")?.EndsWith(package, StringComparison.Ordinal) != true) continue;
            // Only from the repository itself.
            if (Text(asset, "browser_download_url") is not { } url || !url.StartsWith($"https://github.com/{repository}/releases/download/", StringComparison.OrdinalIgnoreCase)) continue;
            if (Text(asset, "digest") is { } sum && sum.StartsWith("sha256:", StringComparison.Ordinal)) _sums[url] = sum[7..];
            var size = asset.TryGetProperty("size", out var bytes) && bytes.TryGetInt64(out var known) ? known : 0;
            return new(true, new(version, page, url, size), $"Version {version} is available.");
        }
        // Its packages are still on their way up.
        return UpToDate;
    }

    private static string? Text(JsonElement of, string name) => of.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    /// <summary>Installed on Windows, it downloads the setup and hands over to it; elsewhere the release's page opens.</summary>
    public async Task<AppUpdateInstallResult> InstallAsync(AvailableAppUpdate update, Action<long, long> progress, CancellationToken cancel)
    {
        if (!Installed)
        {
            await Launcher.OpenAsync(update.ReleaseUrl).ConfigureAwait(false);
            return AppUpdateInstallResult.ReleasePageOpened;
        }
        var folder = Path.Combine(FileSystem.CacheDirectory, "updates");
        var setup = await DownloadAsync(update, folder, progress, cancel).ConfigureAwait(false);
        using var started = Process.Start(new ProcessStartInfo(setup, Environment.GetCommandLineArgs().Contains("--software") ? "/UPDATE /SOFTWARE" : "/UPDATE") { UseShellExecute = true });
        AppLog.Info("update", $"The setup of {update.Version} takes over");
        // It waits for this one to close, then opens the new one.
        MainThread.BeginInvokeOnMainThread(() => DesktopWindow.Top?.Close());
        return AppUpdateInstallResult.InstallerOpened;
    }

    internal async Task<string> DownloadAsync(AvailableAppUpdate update, string folder, Action<long, long> progress, CancellationToken cancel)
    {
        // Without its sum there is no telling what came.
        if (!_sums.TryGetValue(update.DownloadUrl, out var sum)) throw Broken("the release has no checksum");
        Directory.CreateDirectory(folder);
        foreach (var old in Directory.EnumerateFiles(folder, "PKForge-*-setup.exe*")) File.Delete(old);
        var setup = Path.Combine(folder, "PKForge-update-setup.exe");
        var part = setup + ".part";
        using (var request = Ask(update.DownloadUrl))
        using (var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel).ConfigureAwait(false))
        {
            response.EnsureSuccessStatusCode();
            var total = response.Content.Headers.ContentLength ?? update.SizeBytes;
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            await using (var from = await response.Content.ReadAsStreamAsync(cancel).ConfigureAwait(false))
            await using (var to = File.Create(part))
            {
                var buffer = new byte[128 * 1024];
                long done = 0;
                while (await from.ReadAsync(buffer, cancel).ConfigureAwait(false) is > 0 and var read)
                {
                    hash.AppendData(buffer, 0, read);
                    await to.WriteAsync(buffer.AsMemory(0, read), cancel).ConfigureAwait(false);
                    progress(done += read, total);
                }
            }
            if (!Convert.ToHexString(hash.GetHashAndReset()).Equals(sum, StringComparison.OrdinalIgnoreCase))
            {
                File.Delete(part);
                throw Broken("its checksum is another");
            }
        }
        File.Move(part, setup, overwrite: true);
        return setup;
    }

    private static InvalidDataException Broken(string why)
    {
        AppLog.Warn("update", $"The update was not used: {why}");
        return new("The update couldn't be downloaded. Try again later.");
    }

    private HttpRequestMessage Ask(string url)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd($"PKForge-Desktop/{installed}");
        return request;
    }
}
