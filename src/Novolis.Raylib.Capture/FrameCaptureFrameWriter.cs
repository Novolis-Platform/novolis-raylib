using Novolis.Raylib.Rendering;

namespace Novolis.Raylib.Capture;

internal static class FrameCaptureFrameWriter
{
    internal static void TryWrite(FrameCapturePipelineState state)
    {
        if (!FrameCaptureCadence.ShouldCapture(state))
            return;

        if (!ScreenFramebufferCapture.TryExportFramebufferToPng(out var png))
            return;

        var frame = FrameCaptureCadence.CreateFrame(state, png);
        state.FrameChannel!.Writer.TryWrite(frame);
    }
}