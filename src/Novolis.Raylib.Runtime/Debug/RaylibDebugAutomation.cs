using Novolis.Raylib.Interop;

namespace Novolis.Raylib.Debug;

internal static class RaylibDebugAutomation
{
    internal static void Start()
    {
        EnableOffscreenHarness();
        EnableMemoryCapture();
        EnableCaptureGate();
    }

    internal static void Reset()
    {
        DisableOffscreenHarness();
        DisableMemoryCapture();
        DisableCaptureGate();
        RaylibDebug.RefreshFromEnvironment();
    }

    static void EnableOffscreenHarness() => RaylibDebug.NativeOffscreenTestHarnessEnabled = true;

    static void EnableMemoryCapture() => RaylibDebug.MemoryFramebufferCaptureEnabled = true;

    static void EnableCaptureGate() => RaylibDebugCaptureGate.ProgrammaticEnabled = true;

    static void DisableOffscreenHarness() => RaylibDebug.NativeOffscreenTestHarnessEnabled = false;

    static void DisableMemoryCapture() => RaylibDebug.MemoryFramebufferCaptureEnabled = false;

    static void DisableCaptureGate() => RaylibDebugCaptureGate.ProgrammaticEnabled = false;
}