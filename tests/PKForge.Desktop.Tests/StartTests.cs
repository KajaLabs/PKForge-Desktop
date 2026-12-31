using PKForge.App;

namespace PKForge.Desktop.Tests;

public class StartTests
{
    [Fact]
    public void AFileAnotherOneHoldsIsToldFromOtherTroubles()
    {
        var path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        FileStream Open(string at) => new(at, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
        using var held = Open(path);
        Assert.True(Program.Taken(Assert.ThrowsAny<IOException>(() => Open(path))));
        Assert.False(Program.Taken(Assert.ThrowsAny<IOException>(() => Open(Path.Combine(path + "-none", "x")))));
    }
}
