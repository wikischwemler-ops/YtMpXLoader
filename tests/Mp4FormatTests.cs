using Xunit;

namespace YtMp3Loader.Tests;

public class Mp4FormatTests
{
    private const string Aac = "\n  Stream #0:1: Audio: aac (LC) (mp4a / 0x6134706D), 44100 Hz, stereo", Opus = "\n  Stream #0:1: Audio: opus (Opus / 0x7375704F), 48000 Hz, stereo";

    [Theory]
    [InlineData("Video: h264 (High) (avc1 / 0x31637661), yuv420p(progressive), 854x480 [SAR 1:1 DAR 427:240], 400 kb/s" + Aac, 480, true, true)]
    [InlineData("Video: h264 (High) (avc1 / 0x31637661), yuv420p(progressive), 1280x720 [SAR 1:1 DAR 16:9], 772 kb/s", 720, false, true)]
    [InlineData("Video: av1 (libaom-av1) (Main) (av01 / 0x31307661), yuv420p(tv, bt709), 854x480 [SAR 1:1 DAR 427:240]" + Opus, 480, false, false)]
    [InlineData("Video: h264 (High 10) (avc1 / 0x31637661), yuv420p10le(progressive), 854x480" + Aac, 480, false, true)]
    [InlineData("Audio: mp3, 44100 Hz, stereo, fltp, 320 kb/s", 0, false, false)]
    public void KnowsWhatAnIphonePlays(string output, int height, bool video, bool audio) =>
        Assert.Equal(new Mp4Format.Info(height, video, audio), Mp4Format.Read(output));
}
