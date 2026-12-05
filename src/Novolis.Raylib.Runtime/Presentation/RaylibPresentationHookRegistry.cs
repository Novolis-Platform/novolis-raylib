namespace Novolis.Raylib.Runtime.Presentation;

internal static class RaylibPresentationHookRegistry
{
    internal static void Apply(Action? onFramePresented, bool enabled)
    {
        RaylibPresentationHooks.SetHandler(onFramePresented);
        RaylibPresentationHooks.SetEnabled(enabled && onFramePresented is not null);
    }
}