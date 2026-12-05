namespace Novolis.Raylib;

internal static class RaylibNativeLibraryPaths
{
    internal static string FileName =>
        OperatingSystem.IsWindows() ? "raylib.dll" :
        OperatingSystem.IsMacOS() ? "libraylib.dylib" :
        "libraylib.so";
}