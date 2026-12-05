using System.Runtime.InteropServices;
using Novolis.Raylib.Interop;

namespace Novolis.Raylib;

internal static class ImguiShimInitializer
{
    internal static bool TryInitialize(
        string baseDir,
        out string? failureMessage)
    {
        failureMessage = null;
        var raylibPath = Path.Combine(baseDir, RaylibNativeLibraryPaths.FileName);
        if (File.Exists(raylibPath))
            NativeLibrary.TryLoad(raylibPath, out _);

        var shimPath = Path.Combine(baseDir, ImguiShimLibraryPaths.FileName);
        if (!NativeLibrary.TryLoad(shimPath, out var module))
        {
            failureMessage = BuildShimLoadFailureMessage(shimPath, baseDir);
            return false;
        }

        if (ImguiShimExports.TryBindShim(module, out var bindError))
            return true;

        NativeLibrary.Free(module);
        failureMessage =
            $"ImGui shim export binding failed ({ImguiShimLibraryPaths.FileName}): {bindError}. Regenerate interop and rebuild native with 'dotnet run --project codegen/Novolis.Raylib.Pipeline -- run maintainer' (see pipeline/raylib6/BUILDING.txt).";
        return false;
    }

    static string BuildShimLoadFailureMessage(string shimPath, string baseDir)
    {
        var fileName = Path.GetFileName(shimPath);
        return
            $"Required ImGui native shim was not loaded: expected '{fileName}' in '{baseDir}'. "
            + "Run: dotnet run --project codegen/Novolis.Raylib.Pipeline -- run maintainer";
    }
}