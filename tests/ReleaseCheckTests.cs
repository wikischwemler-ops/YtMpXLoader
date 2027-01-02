using Xunit;

namespace YtMp3Loader.Tests;

public class ReleaseCheckTests
{
    [Fact]
    public void Finds_the_setup_and_compares_versions()
    {
        var r = ReleaseCheck.Parse("""
            {"tag_name":"v2.4.0","assets":[{"name":"SHA256SUMS.txt","browser_download_url":"https://x/s"},
            {"name":"YT-MPx-Loader-Setup-2.4.0.exe","browser_download_url":"https://x/y.exe","digest":"sha256:ab"}]}
            """)!;
        Assert.Equal(new LatestRelease(new Version(2, 4, 0), "YT-MPx-Loader-Setup-2.4.0.exe", "https://x/y.exe", "ab"), r);
        Assert.True(ReleaseCheck.IsNewer(r.Version, new Version(2, 3, 9, 0)));
        Assert.False(ReleaseCheck.IsNewer(r.Version, new Version(2, 4, 0, 0)));
        Assert.Null(ReleaseCheck.Parse("{}"));
        Assert.Null(ReleaseCheck.Parse("<html>"));
    }
}
