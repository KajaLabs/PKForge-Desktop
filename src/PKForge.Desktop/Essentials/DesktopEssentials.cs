using System.Diagnostics;
using System.Reflection;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using Microsoft.Maui.Graphics;
using IClipboard = Microsoft.Maui.ApplicationModel.DataTransfer.IClipboard;
using ILauncher = Microsoft.Maui.ApplicationModel.ILauncher;

namespace PKForge.App;

/// <summary>What MAUI Essentials leaves to the platform, for a desktop.</summary>
internal static class DesktopEssentials
{
    /// <summary>
    /// MAUI only lets its own platforms fill these in; each facade has a non-public setter for it.
    /// A facade without one would break every page that uses it, so it fails here, at the start.
    /// </summary>
    public static void Install()
    {
        Fill(typeof(FileSystem), new DesktopFileSystem());
        Fill(typeof(Preferences), DesktopPreferences.Only);
        Fill(typeof(Clipboard), new DesktopClipboard());
        Fill(typeof(Share), new DesktopShare());
        Fill(typeof(Launcher), new DesktopLauncher());
        Fill(typeof(DeviceDisplay), new DesktopDisplay());
        Fill(typeof(AppInfo), new DesktopAppInfo());
        Fill(typeof(Connectivity), new DesktopConnectivity());
        Fill(typeof(HapticFeedback), new DesktopHaptics());
        Fill(typeof(FilePicker), new DesktopMauiPicker());
    }

    private static void Fill(Type facade, object with)
    {
        var set = facade.GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            .FirstOrDefault(m => m.Name is "SetDefault" or "SetCurrent" && m.GetParameters() is [var one] && one.ParameterType.IsInstanceOfType(with))
            ?? throw new MissingMethodException($"{facade.Name} takes no implementation.");
        set.Invoke(null, [with]);
    }

    /// <summary>Opens a page, a file or a folder with the program the computer has for it.</summary>
    public static bool Open(string target)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            return true;
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            Services.AppLog.Warn("desktop", $"Nothing could open it: {error.Message}");
            return false;
        }
    }
}

internal sealed class DesktopFileSystem : IFileSystem
{
    public string AppDataDirectory => DesktopPaths.Data;
    public string CacheDirectory => DesktopPaths.Cache;

    public Task<Stream> OpenAppPackageFileAsync(string filename)
    {
        try { return Task.FromResult<Stream>(File.OpenRead(Path.Combine(DesktopPaths.Assets, filename))); }
        catch (DirectoryNotFoundException error) { return Task.FromException<Stream>(new FileNotFoundException(error.Message, filename)); }
        catch (Exception error) { return Task.FromException<Stream>(error); }
    }

    public Task<bool> AppPackageFileExistsAsync(string filename) => Task.FromResult(File.Exists(Path.Combine(DesktopPaths.Assets, filename)));
}

internal sealed class DesktopClipboard : IClipboard
{
    private static Avalonia.Input.Platform.IClipboard? Board => DesktopWindow.Top?.Clipboard;

    public bool HasText => Board is not null;
    public event EventHandler<EventArgs>? ClipboardContentChanged;

    public async Task SetTextAsync(string? text)
    {
        if (Board is { } board) await board.SetTextAsync(text ?? "");
        ClipboardContentChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task<string?> GetTextAsync() => Board is { } board ? await board.TryGetTextAsync() : null;
}

/// <summary>A phone shares a file with another app; a computer saves it where the player says.</summary>
internal sealed class DesktopShare : IShare
{
    public Task RequestAsync(ShareTextRequest request) => Clipboard.Default.SetTextAsync(request.Text ?? request.Uri);

    public Task RequestAsync(ShareFileRequest request) => request.File is { } file ? SaveAsync(request.Title, file.FullPath) : Task.CompletedTask;

    public async Task RequestAsync(ShareMultipleFilesRequest request)
    {
        var files = request.Files?.Select(file => file.FullPath).ToList() ?? [];
        if (files.Count == 1) { await SaveAsync(request.Title, files[0]); return; }
        if (files.Count == 0) return;
        var picked = await DesktopWindow.AskAsync(storage => storage.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = $"Save {files.Count} files to" }));
        if (picked.FirstOrDefault()?.TryGetLocalPath() is not { } folder) return;
        foreach (var file in files)
        {
            var taken = Directory.EnumerateFileSystemEntries(folder).Select(entry => Path.GetFileName(entry)!).ToList();
            File.Copy(file, Path.Combine(folder, Domain.SaveInsights.FreeFileName(Path.GetFileName(file), taken)));
        }
    }

    private static async Task SaveAsync(string? title, string path)
    {
        var target = await DesktopWindow.AskAsync(storage => storage.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = string.IsNullOrEmpty(title) ? "Save a copy" : $"Save {title}",
            SuggestedFileName = Path.GetFileName(path),
            DefaultExtension = Path.GetExtension(path).TrimStart('.'),
            ShowOverwritePrompt = true,
        }));
        if (target?.TryGetLocalPath() is { } to && Path.GetFullPath(to) != Path.GetFullPath(path)) File.Copy(path, to, overwrite: true);
    }
}

internal sealed class DesktopLauncher : ILauncher
{
    public Task<bool> CanOpenAsync(Uri uri) => Task.FromResult(uri.Scheme is "http" or "https" or "mailto");
    public async Task<bool> OpenAsync(Uri uri) => await CanOpenAsync(uri) && DesktopEssentials.Open(uri.AbsoluteUri);
    public Task<bool> TryOpenAsync(Uri uri) => OpenAsync(uri);
    public Task<bool> OpenAsync(OpenFileRequest request) => Task.FromResult(request.File is { } file && DesktopEssentials.Open(file.FullPath));
}

/// <summary>The window stands for a handheld's screen: its size and its density are the window's.</summary>
internal sealed class DesktopDisplay : IDeviceDisplay
{
    public bool KeepScreenOn { get; set; }
    public DisplayInfo MainDisplayInfo => DesktopWindow.Display;
    public event EventHandler<DisplayInfoChangedEventArgs>? MainDisplayInfoChanged
    {
        add => DesktopWindow.DisplayChanged += value;
        remove => DesktopWindow.DisplayChanged -= value;
    }
}

internal sealed class DesktopAppInfo : IAppInfo
{
    private static readonly Version Built = typeof(App).Assembly.GetName().Version ?? new(0, 0);

    public string PackageName => "org.pkforge.desktop";
    public string Name => "PKForge";
    public string VersionString => Built.ToString(3);
    /// <summary>The PKForge this one is made from.</summary>
    public static string Upstream { get; } = typeof(App).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), false)
        .Cast<System.Reflection.AssemblyMetadataAttribute>().FirstOrDefault(m => m.Key == "PKForgeVersion")?.Value ?? "";
    public Version Version => Built;
    public string BuildString => Built.ToString();
    public AppTheme RequestedTheme => AppTheme.Dark;
    public AppPackagingModel PackagingModel => AppPackagingModel.Unpackaged;
    public LayoutDirection RequestedLayoutDirection => LayoutDirection.LeftToRight;
    public void ShowSettingsUI() { }
}

internal sealed class DesktopConnectivity : IConnectivity
{
    // Whether a network is there; whether it reaches anything is found out by asking.
    public NetworkAccess NetworkAccess =>
        System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable() ? NetworkAccess.Internet : NetworkAccess.None;
    public IEnumerable<ConnectionProfile> ConnectionProfiles => [ConnectionProfile.Ethernet];
#pragma warning disable CS0067 // nothing listens for it
    public event EventHandler<ConnectivityChangedEventArgs>? ConnectivityChanged;
#pragma warning restore CS0067
}

/// <summary>A held press is felt in the controller, when one is in use. A tick for each button would be a motor's rattle.</summary>
internal sealed class DesktopHaptics : IHapticFeedback
{
    public bool IsSupported => true;
    public void Perform(HapticFeedbackType type) { if (type == HapticFeedbackType.LongPress) Gamepads.Rumble(); }
}

internal sealed class DesktopMauiPicker : IFilePicker
{
    public async Task<FileResult?> PickAsync(PickOptions? options = null) => (await PickAsync(options, many: false)).FirstOrDefault();
    public async Task<IEnumerable<FileResult?>> PickMultipleAsync(PickOptions? options = null) => await PickAsync(options, many: true);

    private static async Task<IReadOnlyList<DesktopFile>> PickAsync(PickOptions? options, bool many)
    {
        var picked = await DesktopWindow.AskAsync(storage => storage.OpenFilePickerAsync(new FilePickerOpenOptions { Title = options?.PickerTitle ?? "Choose a file", AllowMultiple = many }));
        return [.. picked.Select(file => file.TryGetLocalPath()).OfType<string>().Select(path => new DesktopFile(path))];
    }
}

/// <summary>A picked file; MAUI's own can't be opened off its platforms.</summary>
internal sealed class DesktopFile(string path) : FileResult(path, "application/octet-stream")
{
    public new Task<Stream> OpenReadAsync() => Task.FromResult<Stream>(File.OpenRead(FullPath));
}
