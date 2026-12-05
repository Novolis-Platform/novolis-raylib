using System.Diagnostics;
using System.Threading.Channels;
using Novolis.Raylib.Runtime.Presentation;
using Novolis.Raylib.Rendering;

namespace Novolis.Raylib.Capture;

internal sealed class FrameCapturePipelineState
{
    private System.Threading.Channels.Channel<CapturedFrame>? _frames;
    private int _frameIndex;
    private readonly Stopwatch _stopwatch = new();
    private CaptureStreamOptions? _options;

    internal ChannelReader<CapturedFrame>? Reader => _frames?.Reader;

    internal void Start(CaptureStreamOptions options)
    {
        Stop();
        _options = options;
        _frameIndex = 0;
        _stopwatch.Restart();
        _frames = System.Threading.Channels.Channel.CreateBounded<CapturedFrame>(new BoundedChannelOptions(options.MaxBufferedFrames)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = true,
        });

        RaylibPresentationHooks.Register(() => FrameCaptureFrameWriter.TryWrite(this), enabled: true);
    }

    internal void Stop()
    {
        RaylibPresentationHooks.Register(null, enabled: false);
        _frames = null;
        _options = null;
        _frameIndex = 0;
        _stopwatch.Reset();
    }

    internal CaptureStreamOptions? Options => _options;
    internal System.Threading.Channels.Channel<CapturedFrame>? FrameChannel => _frames;
    internal int FrameIndex { get => _frameIndex; set => _frameIndex = value; }
    internal Stopwatch Stopwatch => _stopwatch;
}