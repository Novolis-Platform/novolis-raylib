using System.Runtime.InteropServices;

namespace Novolis.Raylib;

internal static class RaylibTraceInitializer
{
    internal static bool TryInitialize(string baseDir, out string? failureMessage)
    {
        failureMessage = null;
        var raylibPath = Path.Combine(baseDir, RaylibNativeLibraryPaths.FileName);
        if (File.Exists(raylibPath))
            NativeLibrary.TryLoad(raylibPath, out _);

        var path = Path.Combine(baseDir, TraceLibraryName);
        if (NativeLibrary.TryLoad(path, out _))
            return true;

        failureMessage = BuildLoadFailureMessage(path, baseDir);
        return false;
    }

    static string BuildLoadFailureMessage(string shimPath, string baseDir)
    {
        var fileName = Path.GetFileName(shimPath);
        return
            $"Required raylib trace native module was not loaded: expected '{fileName}' in the application base directory '{baseDir}'. "
            + "From the repository root run: dotnet run --project codegen/Novolis.Raylib.Pipeline -- run maintainer. "
            + "See pipeline/raylib6/BUILDING.txt.";
    }

    static string TraceLibraryName =>
        OperatingSystem.IsWindows() ? "novolis_raylib_trace.dll" :
        OperatingSystem.IsMacOS() ? "libnovolis_raylib_trace.dylib" :
        "libnovolis_raylib_trace.so";
}