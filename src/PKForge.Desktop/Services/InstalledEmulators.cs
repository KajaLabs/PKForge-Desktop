using PKForge.Domain;
using SkiaSharp;

namespace PKForge.App.Services;

/// <summary>An emulator PKForge reads: its name, the consoles it is for, and the folder to choose for it.</summary>
/// <param name="Kind">Null when it is linked by one file.</param>
internal sealed record EmulatorEntry(string Name, string Consoles, EmulatorKind? Kind, string? Folder)
{
    /// <summary>What to choose for it, said by the setup's voice.</summary>
    public string Hint => Folder is { } folder ? $"For {Name}, pick {folder}." : "Pick a save file of any game.";
}

/// <summary>Every emulator PKForge reads on a computer, those whose folder is here first.</summary>
internal static class InstalledEmulators
{
    public static readonly EmulatorEntry File = new("One save file", "Any game", null, null);

    private static readonly EmulatorEntry[] Known =
    [
        new("RetroArch", "GB, GBC, GBA, DS", EmulatorKind.RetroArch, "its saves folder"),
        new("mGBA", "GB, GBC, GBA", EmulatorKind.Mgba, "the folder with your games"),
        new("melonDS", "DS", EmulatorKind.MelonDS, "your .sav folder"),
        new("DeSmuME", "DS", EmulatorKind.DeSmuME, "its Battery folder"),
        new("Azahar", "3DS", EmulatorKind.Azahar, "its user folder"),
        new("Eden", "Switch", EmulatorKind.Eden, "its data folder"),
        new("Ryujinx", "Switch", EmulatorKind.Ryujinx, "its data folder"),
        new("Citron", "Switch", EmulatorKind.Citron, "its data folder"),
        new("Suyu", "Switch", EmulatorKind.Suyu, "its data folder"),
        new("yuzu", "Switch", EmulatorKind.Yuzu, "its data folder"),
        new("Lime3DS", "3DS", EmulatorKind.Lime3DS, "its user folder"),
        new("Citra", "3DS", EmulatorKind.Citra, "its user folder"),
        new("VBA-M", "GB, GBC, GBA", EmulatorKind.VbaM, "your .sav folder"),
        new("SameBoy", "GB, GBC", EmulatorKind.SameBoy, "the folder with your games"),
        new("BizHawk", "GB, GBC, GBA, DS", EmulatorKind.BizHawk, "its SaveRAM folder"),
        new("Dolphin", "GameCube, Wii", EmulatorKind.Dolphin, "the folder with GC and Wii"),
        new("Save folder", "Any emulator", EmulatorKind.SaveFolder, "any folder with saves"),
    ];

    /// <summary>The emulators in the order to offer them; a single file comes last.</summary>
    public static IReadOnlyList<(EmulatorEntry Entry, SKImage? Icon)> Read()
    {
        var found = Known.Select(entry => (Entry: entry, Here: EmulatorFolders.Find(entry.Kind!.Value) is not null)).ToList();
        return [.. found.Where(e => e.Here).Concat(found.Where(e => !e.Here)).Select(e => (e.Entry, (SKImage?)null)), (File, null)];
    }

    /// <summary>The same, before the computer was asked.</summary>
    public static IReadOnlyList<(EmulatorEntry Entry, SKImage? Icon)> Unasked => [.. Known.Append(File).Select(entry => (entry, (SKImage?)null))];
}
