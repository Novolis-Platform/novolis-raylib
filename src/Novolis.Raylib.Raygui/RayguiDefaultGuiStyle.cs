namespace Novolis.Raylib.Interop;

internal static class RayguiDefaultGuiStyle
{
    internal static unsafe void Apply() => RayguiShimExports.GuiLoadStyleDefault_ptr();
}