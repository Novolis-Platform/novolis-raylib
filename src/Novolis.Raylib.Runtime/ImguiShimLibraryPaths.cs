namespace Novolis.Raylib;

internal static class ImguiShimLibraryPaths
{
    internal static string FileName =>
        OperatingSystem.IsWindows() ? "novolis_imgui.dll" :
        OperatingSystem.IsMacOS() ? "libnovolis_imgui.dylib" :
        "libnovolis_imgui.so";
}