namespace Novolis.Raylib;

/// <summary>
/// Loads the in-box <c>novolis_imgui</c> native module (cimgui + raylib-cimgui; see <c>native/raylib6-with-imgui</c>).
/// </summary>
public static class ImguiShimHost
{
    private static readonly object Gate = new();
    private static int _state;
    private static string? _failureMessage;

    /// <summary>Loads and binds the ImGui native shim; throws if the module or exports are missing.</summary>
    public static void EnsureInitialized() =>
        NativeModuleLoadHost.EnsureReady(
            ref _state,
            Gate,
            ref _failureMessage,
            () => ImguiShimInitializer.TryInitialize(AppContext.BaseDirectory, out var message)
                ? null
                : message);
}