using System.Threading.Channels;

namespace Novolis.Raylib.Capture;

/// <summary>Streams framebuffer PNGs when a <see cref="FrameCaptureSession"/> is active.</summary>
public static class FrameCapturePipeline
{
    private static readonly FrameCapturePipelineState State = new();

    /// <summary>Reader for captured frames, or <see langword="null"/> when capture is stopped.</summary>
    public static ChannelReader<CapturedFrame>? Reader => State.Reader;

    /// <summary>Starts presentation-hook capture with the given options.</summary>
    /// <param name="options">Capture cadence and channel capacity.</param>
    public static void Start(CaptureStreamOptions options) => State.Start(options);

    /// <summary>Stops capture and unregisters the presentation hook.</summary>
    public static void Stop() => State.Stop();
}