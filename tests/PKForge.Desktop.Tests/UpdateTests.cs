using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace PKForge.App.Tests;

public sealed class UpdateTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("pkforge-updates").FullName;
    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private const string Repo = "someone/PKForge-Desktop", Base = $"https://github.com/{Repo}/releases/download/v3.3.3/";
    private static readonly byte[] Setup = Encoding.UTF8.GetBytes("a setup");

    private sealed class Server(Func<string, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel) => Task.FromResult(answer(request.RequestUri!.ToString()));
    }

    private static string Release(string tag = "v3.3.3", string? url = null, string? sum = null) =>
        $$"""{"tag_name":"{{tag}}","assets":[{"name":"PKForge-desktop-3.3.3-win-x64.zip","browser_download_url":"{{Base}}z.zip","size":9},{"name":"PKForge-desktop-3.3.3-setup.exe","browser_download_url":"{{url ?? Base + "s.exe"}}","size":7,"digest":"sha256:{{sum ?? Convert.ToHexString(SHA256.HashData(Setup)).ToLowerInvariant()}}"}]}""";

    private static DesktopUpdates Updates(string installed = "3.3.2", string repository = Repo, Func<string, HttpResponseMessage>? answer = null) =>
        new(repository, installed, new HttpClient(new Server(answer ?? (_ => new(HttpStatusCode.OK) { Content = new ByteArrayContent(Setup) }))));

    [Fact]
    public void A_newer_release_offers_this_computers_package()
    {
        var check = Updates().Read(Release(), "-setup.exe");
        Assert.True(check.IsAvailable);
        Assert.Equal(Base + "s.exe", check.Update!.DownloadUrl);
        Assert.Equal($"https://github.com/{Repo}/releases/tag/v3.3.3", check.Update.ReleaseUrl);
    }

    [Theory]
    [InlineData("3.3.2", "v3.3.2.1", true)]
    [InlineData("3.3.2.1", "v3.3.2.1", false)]
    [InlineData("3.3.2.1", "v3.3.2.2", true)]
    [InlineData("3.3.2.4", "v3.3.3", true)]
    [InlineData("3.3.3", "v3.3.2.9", false)]
    public void A_second_desktop_release_of_the_same_PKForge_is_newer(string installed, string tag, bool newer) =>
        Assert.Equal(newer, Updates(installed).Read(Release(tag), "-setup.exe").IsAvailable);

    [Fact]
    public void Nothing_is_offered_without_this_computers_package_or_from_another_place()
    {
        Assert.False(Updates().Read(Release(), "-osx-x64.tar.gz").IsAvailable);
        Assert.False(Updates().Read("""{"tag_name":"v9.0.0"}""", "-setup.exe").IsAvailable);
        Assert.False(Updates().Read(Release(url: "https://example.com/s.exe"), "-setup.exe").IsAvailable);
        Assert.False(Updates().Read(Release(url: "https://github.com/another/repo/releases/download/v3.3.3/s.exe"), "-setup.exe").IsAvailable);
    }

    [Fact]
    public async Task A_copy_built_by_hand_asks_nobody()
    {
        var check = await Updates(repository: "", answer: _ => throw new InvalidOperationException("asked")).CheckAsync(default);
        Assert.False(check.IsAvailable);
    }

    [Fact]
    public async Task A_repository_without_releases_is_up_to_date() =>
        Assert.False((await Updates(answer: _ => new(HttpStatusCode.NotFound)).CheckAsync(default)).IsAvailable);

    [Fact]
    public async Task The_setup_is_kept_only_when_its_sum_is_right()
    {
        var good = Updates();
        var told = 0L;
        var file = await good.DownloadAsync(good.Read(Release(), "-setup.exe").Update!, _folder, (done, _) => told = done, default);
        Assert.Equal(Setup, File.ReadAllBytes(file));
        Assert.Equal(Setup.Length, told);

        var bad = Updates();
        var update = bad.Read(Release(sum: new string('0', 64)), "-setup.exe").Update!;
        await Assert.ThrowsAsync<InvalidDataException>(() => bad.DownloadAsync(update, _folder, (_, _) => { }, default));
        Assert.Empty(Directory.GetFiles(_folder));
    }
}
