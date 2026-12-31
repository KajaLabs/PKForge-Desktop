using System.Runtime.CompilerServices;
using PKHeX.Core;
using PKForge.App;
using PKForge.App.Services;
using PKForge.App.Views;
using PKForge.Domain;
using PKForge.Engine;

namespace PKForge.Desktop.Tests;

public sealed class FileTests : IDisposable
{
    private static readonly string Data = Path.Combine(Path.GetTempPath(), $"pkforge-tests-{Guid.NewGuid():N}");

    // Never the player's own settings.
    [ModuleInitializer]
    internal static void Apart()
    {
        Environment.SetEnvironmentVariable("PKFORGE_DATA", Data);
        DesktopEssentials.Install();
    }

    private readonly string _folder = Directory.CreateTempSubdirectory("pkforge-files-").FullName;

    public void Dispose() => Directory.Delete(_folder, true);

    private string Put(string path, byte[] bytes)
    {
        path = Path.Combine(_folder, path);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    [Fact]
    public async Task AWriteReplacesTheSaveAndLeavesNothingBeside()
    {
        var path = Put("a.sav", [1, 2, 3]);
        await new DesktopFileAccess().WriteAtomicallyAsync(path, new byte[] { 4, 5 });
        Assert.Equal([4, 5], File.ReadAllBytes(path));
        Assert.Single(Directory.GetFiles(_folder));
    }

    [Fact]
    public async Task ALinkedSaveStaysALink()
    {
        if (OperatingSystem.IsWindows()) return; // needs a right there
        var real = Put("real/a.sav", [1]);
        var link = Path.Combine(_folder, "a.sav");
        File.CreateSymbolicLink(link, real);
        await new DesktopFileAccess().WriteAtomicallyAsync(link, new byte[] { 9 });
        Assert.NotNull(new FileInfo(link).LinkTarget);
        Assert.Equal([9], File.ReadAllBytes(real));
    }

    [Fact]
    public async Task AReadOnlyOrMissingSaveIsRefusedUntouched()
    {
        var path = Put("a.sav", [1]);
        File.SetAttributes(path, FileAttributes.ReadOnly);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(async () => await new DesktopFileAccess().WriteAtomicallyAsync(path, new byte[] { 2 }));
        File.SetAttributes(path, FileAttributes.Normal);
        Assert.Equal([1], File.ReadAllBytes(path));
        await Assert.ThrowsAsync<FileNotFoundException>(async () => await new DesktopFileAccess().WriteAtomicallyAsync(path + "x", new byte[] { 2 }));
    }

    [Fact]
    public void SettingsAreThereTheNextTime()
    {
        var path = Path.Combine(_folder, "settings.json");
        var first = new DesktopPreferences(path);
        first.Set("on", true);
        first.Set("n", 7L);
        first.Set("word", "é");
        var next = new DesktopPreferences(path);
        Assert.True(next.Get("on", false));
        Assert.Equal(7L, next.Get("n", 0L));
        Assert.Equal("é", next.Get("word", ""));
        Assert.Equal(3, next.Get("none", 3));
    }

    // The save of each console in the folders its emulators keep it in.
    [Theory]
    [InlineData(EmulatorKind.Mgba, "Crystal.sav", "gen2")]
    [InlineData(EmulatorKind.VbaM, "Crystal.sav", "gen2")]
    [InlineData(EmulatorKind.SameBoy, "Crystal.sav", "gen2")]
    [InlineData(EmulatorKind.BizHawk, "Crystal.SaveRAM", "gen2")]
    [InlineData(EmulatorKind.SaveFolder, "deep/er/Crystal.srm", "gen2")]
    [InlineData(EmulatorKind.RetroArch, "saves/Gambatte/Crystal.srm", "gen2")]
    [InlineData(EmulatorKind.Ryujinx, "bis/user/save/0000000000000001/0/SaveData.bin", "bdsp")]
    [InlineData(EmulatorKind.Eden, "nand/user/save/0000000000000000/0123456789ABCDEF0123456789ABCDEF/0100000011D90000/SaveData.bin", "bdsp")]
    [InlineData(EmulatorKind.Citron, "nand/user/save/0000000000000000/0123456789ABCDEF0123456789ABCDEF/0100000011D90000/SaveData.bin", "bdsp")]
    [InlineData(EmulatorKind.Yuzu, "nand/user/save/0000000000000000/0123456789ABCDEF0123456789ABCDEF/0100000011D90000/SaveData.bin", "bdsp")]
    [InlineData(EmulatorKind.Suyu, "nand/user/save/0000000000000000/0123456789ABCDEF0123456789ABCDEF/0100000011D90000/SaveData.bin", "bdsp")]
    [InlineData(EmulatorKind.Azahar, "sdmc/Nintendo 3DS/00000000000000000000000000000000/00000000000000000000000000000000/title/00040000/00055d00/data/00000001/main", "xy")]
    [InlineData(EmulatorKind.Citra, "sdmc/Nintendo 3DS/00000000000000000000000000000000/00000000000000000000000000000000/title/00040000/00055d00/data/00000001/main", "xy")]
    [InlineData(EmulatorKind.Lime3DS, "sdmc/Nintendo 3DS/00000000000000000000000000000000/00000000000000000000000000000000/title/00040000/00055d00/data/00000001/main", "xy")]
    public async Task EveryEmulatorsSaveIsFound(EmulatorKind kind, string at, string game)
    {
        var path = Put(at, Save(game));
        var found = await new DesktopEmulatorScanner(new SaveEngine()).ScanAsync(_folder, kind);
        Assert.True(found.Saves.Count == 1, string.Join('\n', found.Diagnostics ?? []));
        Assert.Equal(path, found.Saves[0].DocumentId);
        Assert.Equal(kind, found.Saves[0].Emulator);
    }

    [Fact]
    public async Task RyujinxsWorkingCopyIsNoSecondGame()
    {
        Put("bis/user/save/0000000000000001/0/SaveData.bin", Save("bdsp"));
        Put("bis/user/save/0000000000000001/1/SaveData.bin", Save("bdsp"));
        var found = await new DesktopEmulatorScanner(new SaveEngine()).ScanAsync(_folder, EmulatorKind.Ryujinx);
        Assert.Contains($"{Path.DirectorySeparatorChar}0{Path.DirectorySeparatorChar}", Assert.Single(found.Saves).DocumentId);
    }

    private static byte[] Save(string game)
    {
        if (game == "gen2")
        {
            var sram = new byte[0x8000];
            foreach (var list in new[] { 0x2865, 0x2D10 }) sram[list + 1] = 0xFF;
            return new SAV2(sram, LanguageID.English, GameVersion.C).Write().ToArray();
        }
        var bytes = BlankSaveFile.Get(game == "xy" ? GameVersion.X : GameVersion.BD, "TEST", LanguageID.English).Write().ToArray();
        // A blank 3DS save has no mark at its end; a real one has.
        if (game == "xy") "FEEB"u8.CopyTo(bytes.AsSpan(bytes.Length - 0x1F0));
        return bytes;
    }

    [Fact]
    public void OnlyComputersEmulatorsAreOffered()
    {
        string[] android = ["Linkboy", "Pizza Boy", "My Boy", "My OldBoy", "DraStic", "PokeDaisy", "Afterplay", "MMJ", "Peanuts"];
        var offered = AddGamesPage.Consoles.SelectMany(c => c.Emulators).Select(e => e.Name).Concat(InstalledEmulators.Unasked.Select(e => e.Entry.Name)).ToList();
        Assert.DoesNotContain(offered, name => android.Any(a => name.Contains(a, StringComparison.OrdinalIgnoreCase)));
        Assert.DoesNotContain(AddGamesPage.Consoles.SelectMany(c => c.Emulators), e => $"{e.Folder} {e.Note}".Contains("Android", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void EveryNameOffersItsOwnEmulator() =>
        Assert.All(AddGamesPage.Consoles.SelectMany(c => c.Emulators).Where(e => e.Name != "Other emulator"), e =>
        {
            var kind = AddGamesPage.KindOf(e.Name);
            Assert.NotEqual(EmulatorKind.SaveFolder, kind);
            Assert.Equal(e.Name, App.ViewModels.SaveDescriptions.EmulatorName(kind));
            Assert.Contains(InstalledEmulators.Unasked, i => i.Entry.Kind == kind);
        });
}
