using Novolis.Raylib.Scene;

namespace Novolis.Raylib.Scene.Unit;

public class SceneFfmpegTests
{
    [Test]
    public async Task ParseEncoders_reads_video_codec_names()
    {
        const string listing = """
             V....D libx264              libx264 H.264
             V....D h264_nvenc           NVIDIA NVENC H.264 Encoder
             A....D aac                  AAC
             V..... h264_qsv             H.264
            """;

        var codecs = SceneFfmpeg.ParseEncoders(listing).ToArray();
        await Assert.That(codecs).Contains("libx264");
        await Assert.That(codecs).Contains("h264_nvenc");
        await Assert.That(codecs).Contains("h264_qsv");
        await Assert.That(codecs).DoesNotContain("aac");
    }

    [Test]
    public async Task SelectCodec_prefers_the_first_hardware_encoder_that_probes()
    {
        var codec = SceneFfmpeg.SelectCodec(
            ["libx264", "h264_qsv", "h264_mf"],
            name => name is "h264_qsv" or "h264_mf");
        await Assert.That(codec).IsEqualTo("h264_qsv");
    }

    [Test]
    public async Task SelectCodec_falls_back_to_libx264()
    {
        var codec = SceneFfmpeg.SelectCodec(["libx264", "h264_nvenc"], _ => false);
        await Assert.That(codec).IsEqualTo("libx264");
    }

    [Test]
    public async Task CodecArguments_keep_software_fallback_on_libx264()
    {
        var args = SceneFfmpeg.CodecArguments("libx264");
        await Assert.That(args).Contains("libx264");
        await Assert.That(args).Contains("-crf");
    }

    [Test]
    public async Task TryReadCache_rejects_a_missing_or_mismatched_stamp()
    {
        await Assert.That(SceneFfmpeg.TryReadCache("ffmpeg-missing-for-cache-test", out _)).IsFalse();
    }
}
