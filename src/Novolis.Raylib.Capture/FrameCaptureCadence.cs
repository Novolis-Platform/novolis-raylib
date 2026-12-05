namespace Novolis.Raylib.Capture;

internal static class FrameCaptureCadence
{
    internal static bool ShouldCapture(FrameCapturePipelineState state)
    {
        var options = state.Options;
        if (options is null || state.FrameChannel is null || !RaylibCaptureRuntimeState.IsStreamingActive)
            return false;

        state.FrameIndex++;
        return state.FrameIndex % Math.Max(1, options.CaptureEveryNFrames) == 0;
    }

    internal static CapturedFrame CreateFrame(FrameCapturePipelineState state, byte[] png)
    {
        var sw = Novolis.Raylib.Windowing.Window.GetScreenWidth();
        var sh = Novolis.Raylib.Windowing.Window.GetScreenHeight();
        return new CapturedFrame
        {
            FrameIndex = state.FrameIndex,
            Width = sw,
            Height = sh,
            Png = png,
            Elapsed = state.Stopwatch.Elapsed,
        };
    }
}