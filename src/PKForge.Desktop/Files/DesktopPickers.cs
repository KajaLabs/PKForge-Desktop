using Avalonia.Platform.Storage;
using PKForge.Domain;

namespace PKForge.App;

/// <summary>The computer's own dialogs to choose files.</summary>
public sealed class DesktopDocumentPicker : IDocumentPicker
{
    public async ValueTask<PickedDocument?> PickSaveAsync(CancellationToken cancellationToken = default) =>
        (await PickAsync("Choose a save file", many: false)).FirstOrDefault();

    public async ValueTask<IReadOnlyList<PickedDocument>> PickManyAsync(CancellationToken cancellationToken = default) =>
        await PickAsync("Choose files", many: true);

    private static async Task<IReadOnlyList<PickedDocument>> PickAsync(string title, bool many)
    {
        var picked = await DesktopWindow.AskAsync(storage => storage.CanOpen
            ? storage.OpenFilePickerAsync(new FilePickerOpenOptions { Title = title, AllowMultiple = many })
            : throw new NoPickerException(said: DesktopWindow.NoDialog));
        return [.. picked.Select(file => file.TryGetLocalPath()).OfType<string>().Select(path => new PickedDocument(path, Path.GetFileName(path)))];
    }
}

/// <summary>Chooses a folder, starting where the emulator asked for usually keeps its saves.</summary>
public sealed class DesktopFolderPicker : IFolderPicker
{
    /// <summary>The emulator a folder is about to be asked for; forgotten once it was.</summary>
    internal static EmulatorKind? For { get; set; }

    public async ValueTask<PickedFolder?> PickFolderAsync(CancellationToken cancellationToken = default)
    {
        var kind = For;
        For = null;
        var usual = kind is { } known ? EmulatorFolders.Find(known) : null;
        var picked = await DesktopWindow.AskAsync(async storage => storage.CanPickFolder
            ? await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions
            {
                Title = kind is { } of ? $"Choose {ViewModels.SaveDescriptions.EmulatorName(of)}'s folder" : "Choose a folder",
                SuggestedStartLocation = usual is null ? null : await storage.TryGetFolderFromPathAsync(usual),
            })
            : throw new NoPickerException(said: DesktopWindow.NoDialog));
        return picked.FirstOrDefault()?.TryGetLocalPath() is { } path ? new PickedFolder(Path.TrimEndingDirectorySeparator(path), NameOf(path)) : null;
    }

    /// <summary>A folder's own name and the one above it: "retroarch/saves" says more than "saves".</summary>
    internal static string NameOf(string path)
    {
        var parts = path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 0 ? path : string.Join('/', parts[Math.Max(0, parts.Length - 2)..]);
    }
}
