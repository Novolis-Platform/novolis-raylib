using System.Runtime.InteropServices;
using Novolis.Raylib.Interop;

namespace Novolis.Raylib;

internal static class RayguiShimInitializer
{
    internal static bool TryInitialize(string baseDir, out string? failureMessage)
    {
        failureMessage = null;
        var raylibPath = Path.Combine(baseDir, RayguiNativeLibraryNames.Raylib);
        if (File.Exists(raylibPath))
            NativeLibrary.TryLoad(raylibPath, out _);

        var shimPath = Path.Combine(baseDir, RayguiNativeLibraryNames.Shim);
        if (!NativeLibrary.TryLoad(shimPath, out var module))
        {
            failureMessage = RayguiShimLoadErrors.MissingShim(shimPath, baseDir);
            return false;
        }

        if (!RayguiShimExports.TryBindShim(module, out var bindError))
        {
            NativeLibrary.Free(module);
            failureMessage = RayguiShimLoadErrors.BindFailed(bindError ?? string.Empty);
            return false;
        }

        RayguiDefaultGuiStyle.Apply();
        return true;
    }
}

internal static class RayguiNativeLibraryNames
{
    internal static string Shim =>
        OperatingSystem.IsWindows() ? "novolis_raygui.dll" :
        OperatingSystem.IsMacOS() ? "libnovolis_raygui.dylib" :
        "libnovolis_raygui.so";

    internal static string Raylib =>
        OperatingSystem.IsWindows() ? "raylib.dll" :
        OperatingSystem.IsMacOS() ? "libraylib.dylib" :
        "libraylib.so";
}

internal static class RayguiShimLoadErrors
{
    internal static string MissingShim(string shimPath, string baseDir)
    {
        var fileName = Path.GetFileName(shimPath);
        return $"Required raygui native shim was not loaded: expected '{fileName}' in '{baseDir}'. Run: dotnet run --project codegen/Novolis.Raylib.Pipeline -- run maintainer";
    }

    internal static string BindFailed(string bindError) =>
        $"Raygui shim export binding failed ({RayguiNativeLibraryNames.Shim}): {bindError}. Regenerate interop and rebuild native with 'dotnet run --project codegen/Novolis.Raylib.Pipeline -- run maintainer'.";
}