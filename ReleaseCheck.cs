using System.Text.Json;

namespace YtMp3Loader;

public sealed record LatestRelease(Version Version, string? InstallerName, string? InstallerUrl, string? Sha256);

/// <summary>Wertet die Antwort der GitHub-Releases aus.</summary>
public static class ReleaseCheck
{
    public const string Repository = "wikischwemler-ops/YtMpXLoader";

    public static LatestRelease? Parse(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (!Version.TryParse((root.GetProperty("tag_name").GetString() ?? "").TrimStart('v'), out var version)) return null;
            foreach (var asset in root.GetProperty("assets").EnumerateArray())
            {
                var name = asset.GetProperty("name").GetString() ?? "";
                if (!name.StartsWith("YT-MPx-Loader-Setup-", StringComparison.Ordinal) || !name.EndsWith(".exe", StringComparison.Ordinal)
                    || name.AsSpan().ContainsAny('/', '\\')) continue;
                var sha = asset.TryGetProperty("digest", out var d) && d.GetString() is { } s && s.StartsWith("sha256:", StringComparison.Ordinal) ? s[7..] : null;
                return new LatestRelease(version, name, asset.GetProperty("browser_download_url").GetString(), sha);
            }

            return new LatestRelease(version, null, null, null);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            return null;
        }
    }

    public static bool IsNewer(Version latest, Version current) => ThreeParts(latest) > ThreeParts(current);

    private static Version ThreeParts(Version v) => new(v.Major, v.Minor, Math.Max(0, v.Build));
}
