using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace YtMp3Loader;

/// <summary>
/// Hält die Grenze von 540p auch ein, wenn die Quelle nichts Kleineres anbietet, etwa bei direkten Links auf eine Datei.
/// Dasselbe macht der MCP-Server (mcp/mcp_server.py).
/// </summary>
public static class VideoLimit
{
    public const int MaxHeight = 540;

    /// <summary>Bildhöhe aus der Ausgabe von „ffmpeg -i“, 0 ohne Bild.</summary>
    public static int Height(string ffmpegOutput)
    {
        var match = Regex.Match(ffmpegOutput, @"Video:.*?\b\d{2,5}x(\d{2,5})\b");
        return match.Success ? int.Parse(match.Groups[1].Value) : 0;
    }

    /// <summary>Verkleinert die Datei, falls sie zu groß ist. Schlägt das fehl, bleibt sie erhalten.</summary>
    public static async Task ApplyAsync(string ffmpeg, string file, Action starting, Action<string> log)
    {
        var (_, info) = await RunAsync(ffmpeg, "-hide_banner", "-i", file);
        var height = Height(info);
        if (height <= MaxHeight) return;

        starting();
        log($"Video hat {height}p, wird auf {MaxHeight}p verkleinert: {Path.GetFileName(file)}");
        var target = Path.ChangeExtension(file, ".mp4");
        var small = Path.ChangeExtension(file, ".540p.mp4");
        var (code, output) = await RunAsync(ffmpeg, "-v", "error", "-y", "-i", file, "-map", "0:v:0", "-map", "0:a?", "-vf", $"scale=-2:{MaxHeight}",
            "-c:v", "libx264", "-preset", "veryfast", "-crf", "20", "-pix_fmt", "yuv420p", "-c:a", "copy", "-movflags", "+faststart", small);
        if (code != 0)
        {
            File.Delete(small);
            throw new InvalidOperationException($"Verkleinern auf {MaxHeight}p fehlgeschlagen, {Path.GetFileName(file)} bleibt in voller Größe: {output}");
        }

        File.Delete(file);
        if (!File.Exists(target)) File.Move(small, target);
    }

    private static async Task<(int Code, string Output)> RunAsync(string program, params string[] arguments)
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
