namespace Novolis.Raylib;

/// <summary>
/// Loads <c>novolis_raygui</c> (raygui 5.0 built against raylib 6.2; see <c>native/raylib6-with-raygui</c>).
/// </summary>
public static class RayguiShimHost
{
    private const int StateUninitialized = 0;
    private const int StateReady = 1;
    private const int StateFailed = 2;

    private static readonly object Gate = new();
    private static int _state;
    private static string? _failureMessage;

    /// <summary>Loads and binds the raygui native shim; throws if the module or exports are missing.</summary>
    public static void EnsureInitialized()
    {
        if (Volatile.Read(ref _state) == StateReady)
            return;

        lock (Gate)
            EnsureInitializedLocked();
    }

    private static void EnsureInitializedLocked()
    {
        if (_state == StateReady)
            return;
        if (_state == StateFailed)
            ThrowCachedFailure();

        if (RayguiShimInitializer.TryInitialize(AppContext.BaseDirectory, out var failure))
        {
            _state = StateReady;
            return;
        }

        _failureMessage = failure;
        _state = StateFailed;
        ThrowCachedFailure();
    }

    private static void ThrowCachedFailure() =>
        throw new InvalidOperationException(_failureMessage);
}