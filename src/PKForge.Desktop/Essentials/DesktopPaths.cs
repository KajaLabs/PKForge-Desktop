namespace PKForge.App;

/// <summary>Where PKForge keeps its own files: the Bank, the restore points, the settings.</summary>
internal static class DesktopPaths
{
    /// <summary>
    /// A folder named PKForge-data beside the program makes it portable; the PKFORGE_DATA variable names any other
    /// place. Otherwise each system's own: %LOCALAPPDATA%, ~/Library/Application Support, ~/.local/share.
    /// </summary>
    public static string Data { get; } = Make(FindData());

    public static string Cache { get; } = Make(Path.Combine(Data, "cache"));

    /// <summary>The pictures, fonts, sounds and tables that come with the program.</summary>
    public static string Assets { get; } = Path.Combine(AppContext.BaseDirectory, "assets");

    private static string FindData()
    {
        if (Environment.GetEnvironmentVariable("PKFORGE_DATA") is { Length: > 0 } chosen) return Path.GetFullPath(chosen);
        var beside = Path.Combine(AppContext.BaseDirectory, "PKForge-data");
        if (Directory.Exists(beside)) return beside;
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var root = OperatingSystem.IsMacOS()
            ? Path.Combine(home, "Library", "Application Support")
            : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create);
        return Path.Combine(root.Length > 0 ? root : home, "PKForge");
    }

    private static string Make(string path)
    {
        Directory.CreateDirectory(path);
        return path;
    }
}
