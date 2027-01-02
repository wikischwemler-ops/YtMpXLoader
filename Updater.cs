using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;

namespace YtMp3Loader;

/// <summary>Fragt GitHub nach einer neueren Version und lädt deren Setup.</summary>
public static class Updater
{
    public static Version Current { get; } = Assembly.GetExecutingAssembly().GetName().Version!;

    /// <summary>Die neueste Version oder null, wenn GitHub nicht erreichbar ist.</summary>
    public static async Task<LatestRelease?> CheckAsync()
    {
        try
        {
            using var http = Http(TimeSpan.FromSeconds(10));
            return ReleaseCheck.Parse(await http.GetStringAsync($"https://api.github.com/repos/{ReleaseCheck.Repository}/releases/latest"));
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            return null;
        }
    }

    /// <summary>Lädt das Setup in einen neuen Ordner und vergleicht die Prüfsumme mit der von GitHub.</summary>
    public static async Task<string> DownloadAsync(LatestRelease release)
    {
        if (release.InstallerName is null || release.InstallerUrl is null) throw new IOException("This version has no setup.");
        if (release.Sha256 is null) throw new IOException("GitHub gives no checksum for the setup.");
        var file = Path.Combine(Directory.CreateTempSubdirectory("YT-MPx-Loader-Update-").FullName, release.InstallerName);
        using (var http = Http(TimeSpan.FromMinutes(20)))
        await using (var from = await http.GetStreamAsync(release.InstallerUrl))
        await using (var to = File.Create(file))
            await from.CopyToAsync(to);

        await using var downloaded = File.OpenRead(file);
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(downloaded));
        if (!hash.Equals(release.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new IOException("The checksum of the setup is wrong. It will not be started.");
        return file;
    }

    private static HttpClient Http(TimeSpan timeout)
    {
        var http = new HttpClient { Timeout = timeout };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"YtMpXLoader/{Current.ToString(3)}");
        return http;
    }
}
