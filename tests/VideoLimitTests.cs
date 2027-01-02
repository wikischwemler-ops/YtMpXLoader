using Xunit;

namespace YtMp3Loader.Tests;

public class VideoLimitTests
{
    [Theory]
    [InlineData("  Stream #0:0[0x1](und): Video: h264 (High) (avc1 / 0x31637661), yuv420p(progressive), 1280x720 [SAR 1:1 DAR 16:9], 772 kb/s", 720)]
    [InlineData("  Stream #0:0[0x1](und): Video: av1 (libaom-av1) (Main) (av01 / 0x31307661), yuv420p(tv, bt709), 854x480 [SAR 1:1 DAR 427:240]", 480)]
    [InlineData("  Stream #0:0(und): Audio: mp3, 44100 Hz, stereo, fltp, 320 kb/s", 0)]
    public void ReadsTheHeight(string output, int height) => Assert.Equal(height, VideoLimit.Height(output));
}
