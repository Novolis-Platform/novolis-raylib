using Novolis.Raylib.Abstractions;
using Novolis.Raylib.Interact;
using Novolis.Raylib.Rendering;
using Novolis.Raylib.Timing;
using Novolis.Raylib.Windowing;

namespace Novolis.Raylib.Shell;

internal static class RaylibEmbeddedShellRunner
{
    internal static void RunMainLoop(
        RaylibEmbeddedOptions options,
        IRaylibFrameRenderer frameRenderer,
        Action<RaylibEmbeddedFrame> onFrame,
        byte[] buffer,
        CancellationToken cancellationToken)
    {
        var width = Math.Max(64, options.Width);
        var height = Math.Max(64, options.Height);

        if (options.HideWindow)
            Window.SetConfigFlags(WindowStateFlags.Hidden | WindowStateFlags.Msaa4x);

        Window.Init(width, height, options.WindowTitle);
        if (!Window.IsReady())
        {
            throw new InvalidOperationException(
                "Raylib window is not ready (GLFW or display). Ensure a GPU driver is available.");
        }

        try
        {
            if (options.DisableExitKey)
                Window.SetExitKey((KeyboardKey)0);

            Time.SetTargetFPS(Math.Clamp(options.TargetFps, 1, 240));
            PumpFrames(options, frameRenderer, onFrame, buffer, cancellationToken);
        }
        finally
        {
            Window.Close();
        }
    }

    static void PumpFrames(
        RaylibEmbeddedOptions options,
        IRaylibFrameRenderer frameRenderer,
        Action<RaylibEmbeddedFrame> onFrame,
        byte[] buffer,
        CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            Graphics.BeginDrawing();
            var dt = Time.GetFrameTime();
            var sw = Window.GetScreenWidth();
            var sh = Window.GetScreenHeight();
            frameRenderer.OnFrame(dt, sw, sh);
            Graphics.EndDrawing();

            if (ScreenFramebufferCapture.TryCopyFramebufferToRgba(buffer, sw, sh))
                onFrame(new RaylibEmbeddedFrame(buffer, sw, sh));

            Window.PollInputEvents();
        }
    }
}