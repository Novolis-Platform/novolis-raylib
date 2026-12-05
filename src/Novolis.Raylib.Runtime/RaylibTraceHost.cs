namespace Novolis.Raylib;

/// <summary>
/// Loads the in-box <c>novolis_raylib_trace</c> native module (raylib trace log forwarder; see <c>native/raylib6-platform</c>).
/// </summary>
public static class RaylibTraceHost
{
    private static readonly object Gate = new();
    private static int _state;
    private static string? _failureMessage;

    /// <summary>Loads the raylib trace forwarder native module; throws if it is missing.</summary>
    public static void EnsureInitialized() =>
        NativeModuleLoadHost.EnsureReady(
            ref _state,
            Gate,
            ref _failureMessage,
            () => RaylibTraceInitializer.TryInitialize(AppContext.BaseDirectory, out var message)
                ? null
                : message);
}