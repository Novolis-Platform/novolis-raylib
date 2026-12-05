namespace Novolis.Raylib;

internal static class NativeModuleLoadHost
{
    internal static void EnsureReady(
        ref int state,
        object gate,
        ref string? failureMessage,
        Func<string?> tryInitialize)
    {
        if (Volatile.Read(ref state) == NativeModuleLoadState.Ready)
            return;

        lock (gate)
        {
            if (state == NativeModuleLoadState.Ready)
                return;
            if (state == NativeModuleLoadState.Failed)
                throw new InvalidOperationException(failureMessage);

            var error = tryInitialize();
            if (error is not null)
            {
                failureMessage = error;
                state = NativeModuleLoadState.Failed;
                throw new InvalidOperationException(failureMessage);
            }

            state = NativeModuleLoadState.Ready;
        }
    }
}