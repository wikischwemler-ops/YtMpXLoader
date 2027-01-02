using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace YtMp3Loader;

/// <summary>
/// Sorgt für höchstens 540p und für H.264 mit AAC: AV1, VP9 und Opus spielen viele iPhones nicht ab.
/// Gewandelt wird nur, was noch nicht passt. Dasselbe macht der MCP-Server (mcp/mcp_server.py).
/// </summary>
public static class Mp4Format
{
    public const int MaxHeight = 540;

    /// <summary>Was „ffmpeg -i“ über die Datei sagt; Height ist 0 ohne Bild.</summary>
    public readonly record struct Info(int Height, bool VideoFits, bool AudioFits);

    public static Info Read(string ffmpegOutput)
    {
        var video = Regex.Match(ffmpegOutput, @"Video: (\w+).*?\b\d{2,5}x(\d{2,5})\b");
        var audio = Regex.Match(ffmpegOutput, @"Audio: (\w+)");
        var height = video.Success ? int.Parse(video.Groups[2].Value) : 0;
        return new Info(height,
            video.Success && height <= MaxHeight && video.Groups[1].Value == "h264" && Regex.IsMatch(video.Value, @" yuv420p\b"),
            !audio.Success || audio.Groups[1].Value == "aac");
    }

    /// <summary>Wandelt die Datei um, falls nötig. Schlägt das fehl, bleibt sie erhalten.</summary>
    public static async Task ApplyAsync(string ffmpeg, string file, Action starting, Action<string> log)
    {
        var (_, output) = await RunAsync(ffmpeg, ["-hide_banner", "-i", file]);
        var info = Read(output);
        var target = Path.ChangeExtension(file, ".mp4");
        if (info.Height == 0 || (info.VideoFits && info.AudioFits && target.Equals(file, StringComparison.OrdinalIgnoreCase))) return;

        starting();
        log($"Wird in H.264 mit AAC umgewandelt, höchstens {MaxHeight}p: {Path.GetFileName(file)}");
        var converted = Path.ChangeExtension(file, ".neu.mp4");
        string[] video = info.VideoFits
            ? ["copy"]
            : ["libx264", "-vf", $"scale=-2:{Math.Min(MaxHeight, info.Height / 2 * 2)}", "-preset", "veryfast", "-crf", "20", "-pix_fmt", "yuv420p"];
        string[] audio = info.AudioFits ? ["copy"] : ["aac", "-b:a", "192k"];
        (var code, output) = await RunAsync(ffmpeg, ["-v", "error", "-y", "-i", file, "-map", "0:v:0", "-map", "0:a:0?",
            "-c:v", .. video, "-c:a", .. audio, "-movflags", "+faststart", converted]);
        if (code != 0)
        {
            File.Delete(converted);
            throw new InvalidOperationException($"Umwandeln fehlgeschlagen, {Path.GetFileName(file)} bleibt unverändert: {output}");
        }

        File.Delete(file);
        if (!File.Exists(target)) File.Move(converted, target);
    }

    private static async Task<(int Code, string Output)> RunAsync(string program, string[] arguments)
    {
        var info = new ProcessStartInfo(program)
        {
            RedirectStandardError = true,
            StandardErrorEncoding = Encoding.UTF8,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        using var process = Process.Start(info)!;
        var output = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return (process.ExitCode, output.Trim());
    }
}
