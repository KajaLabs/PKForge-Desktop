using PKForge.Domain;

namespace PKForge.App;

/// <summary>Where each emulator keeps its saves on this computer, when it is left as it was installed.</summary>
internal static class EmulatorFolders
{
    private static string Home => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    private static string Roaming => Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
    private static string Documents => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
    private static string Support => Path.Combine(Home, "Library", "Application Support");
    private static string Config => Environment.GetEnvironmentVariable("XDG_CONFIG_HOME") is { Length: > 0 } set ? set : Path.Combine(Home, ".config");
    private static string Data => Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } set ? set : Path.Combine(Home, ".local", "share");

    private static string Flatpak(string app, params string[] rest) => Path.Combine([Home, ".var", "app", app, .. rest]);

    // A drive that is not ready (an empty card reader) is not asked.
    private static readonly Lazy<string[]> FixedDrives = new(() =>
    {
        try { return [.. DriveInfo.GetDrives().Where(d => d.DriveType is DriveType.Fixed or DriveType.Removable && d.IsReady).Select(d => d.RootDirectory.FullName)]; }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return [@"C:\"]; }
    });

    /// <summary>The first of its usual folders that exists, or null.</summary>
    public static string? Find(EmulatorKind kind) => Usual(kind).FirstOrDefault(Directory.Exists);

    internal static IEnumerable<string> Usual(EmulatorKind kind)
    {
        // EmuDeck keeps every emulator's saves together (it links them there).
        string Deck(params string[] rest) => Path.Combine([Home, "Emulation", "saves", .. rest]);
        // Many Windows emulators are unpacked where the player likes: the usual names, on every drive.
        string[] Drives(params string[] folders) => [.. folders.SelectMany(folder => FixedDrives.Value.Select(drive => Path.Combine(drive, folder)))];
        string Scoop(string app, string folder) => Path.Combine(Home, "scoop", "persist", app, folder);
        string[] DeckWin(string folder) => [.. Drives(Path.Combine("Emulation", "saves", folder)), Deck(folder)];
        if (OperatingSystem.IsWindows())
            return kind switch
            {
                EmulatorKind.RetroArch => [.. Drives(@"RetroArch-Win64\saves", @"RetroArch\saves"), Path.Combine(Roaming, "RetroArch", "saves"), Scoop("retroarch", "saves"),
                    .. Drives(@"Program Files (x86)\Steam\steamapps\common\RetroArch\saves", @"SteamLibrary\steamapps\common\RetroArch\saves"),
                    .. DeckWin(@"retroarch\saves"), .. Drives(@"RetroBat\saves")],
                EmulatorKind.MelonDS => [.. DeckWin(@"melonds\saves"), .. Drives(@"RetroBat\saves\nds")],
                EmulatorKind.Mgba => [.. DeckWin(@"mgba\saves"), .. Drives(@"RetroBat\saves\gba")],
                EmulatorKind.BizHawk => [.. Drives("BizHawk")],
                EmulatorKind.DeSmuME => [.. Drives(@"DeSmuME\Battery")],
                EmulatorKind.Dolphin => [Path.Combine(Roaming, "Dolphin Emulator"), Path.Combine(Documents, "Dolphin Emulator")],
                EmulatorKind.Azahar => [Path.Combine(Roaming, "Azahar")],
                EmulatorKind.Lime3DS => [Path.Combine(Roaming, "Lime3DS")],
                EmulatorKind.Citra => [Path.Combine(Roaming, "Citra")],
                EmulatorKind.Eden => [Path.Combine(Roaming, "eden")],
                EmulatorKind.Citron => [Path.Combine(Roaming, "citron")],
                EmulatorKind.Suyu => [Path.Combine(Roaming, "suyu")],
                EmulatorKind.Yuzu => [Path.Combine(Roaming, "yuzu"), Path.Combine(Roaming, "sudachi")],
                EmulatorKind.Ryujinx => [Path.Combine(Roaming, "Ryujinx")],
                _ => [],
            };
        if (OperatingSystem.IsMacOS())
            return kind switch
            {
                EmulatorKind.RetroArch => [Path.Combine(Documents, "RetroArch", "saves"), Path.Combine(Home, "Documents", "RetroArch", "saves"), Path.Combine(Support, "RetroArch", "saves")],
                EmulatorKind.Dolphin => [Path.Combine(Support, "Dolphin")],
                EmulatorKind.Azahar => [Path.Combine(Support, "Azahar")],
                EmulatorKind.Lime3DS => [Path.Combine(Support, "Lime3DS")],
                EmulatorKind.Citra => [Path.Combine(Support, "Citra")],
                EmulatorKind.Eden => [Path.Combine(Support, "eden")],
                EmulatorKind.Citron => [Path.Combine(Support, "citron")],
                EmulatorKind.Suyu => [Path.Combine(Support, "suyu")],
                EmulatorKind.Yuzu => [Path.Combine(Support, "yuzu"), Path.Combine(Support, "sudachi")],
                EmulatorKind.Ryujinx => [Path.Combine(Support, "Ryujinx")],
                EmulatorKind.DeSmuME => [Path.Combine(Support, "DeSmuME")],
                EmulatorKind.Mgba => [Path.Combine(Support, "OpenEmu", "mGBA", "Battery Saves")],
                _ => [],
            };
        return kind switch
        {
            EmulatorKind.RetroArch => [Path.Combine(Config, "retroarch", "saves"), Flatpak("org.libretro.RetroArch", "config", "retroarch", "saves"),
                Path.Combine(Home, ".steam", "steam", "steamapps", "common", "RetroArch", "saves"), Path.Combine(Home, "snap", "retroarch", "current", ".config", "retroarch", "saves"), Deck("retroarch", "saves")],
            EmulatorKind.Dolphin => [Path.Combine(Data, "dolphin-emu"), Flatpak("org.DolphinEmu.dolphin-emu", "data", "dolphin-emu"), Path.Combine(Home, ".dolphin-emu")],
            EmulatorKind.Azahar => [Path.Combine(Data, "azahar-emu"), Flatpak("org.azahar_emu.Azahar", "data", "azahar-emu")],
            EmulatorKind.Lime3DS => [Path.Combine(Data, "lime3ds-emu"), Flatpak("io.github.lime3ds.Lime3DS", "data", "lime3ds-emu")],
            EmulatorKind.Citra => [Path.Combine(Data, "citra-emu"), Flatpak("org.citra_emu.citra", "data", "citra-emu")],
            EmulatorKind.Eden => [Path.Combine(Data, "eden"), Flatpak("dev.eden_emu.eden", "data", "eden")],
            EmulatorKind.Citron => [Path.Combine(Data, "citron")],
            EmulatorKind.Suyu => [Path.Combine(Data, "suyu")],
            EmulatorKind.Yuzu => [Path.Combine(Data, "yuzu"), Flatpak("org.yuzu_emu.yuzu", "data", "yuzu"), Path.Combine(Data, "sudachi")],
            EmulatorKind.Ryujinx => [Path.Combine(Config, "Ryujinx"), Flatpak("org.ryujinx.Ryujinx", "config", "Ryujinx"), Flatpak("io.github.ryubing.Ryujinx", "config", "Ryujinx")],
            EmulatorKind.DeSmuME => [Path.Combine(Config, "desmume"), Flatpak("org.desmume.DeSmuME", "config", "desmume")],
            EmulatorKind.MelonDS => [Deck("melonds", "saves")],
            EmulatorKind.Mgba => [Deck("mgba", "saves")],
            _ => [],
        };
    }
}
