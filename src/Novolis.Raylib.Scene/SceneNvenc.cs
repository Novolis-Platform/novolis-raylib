using System.Runtime.InteropServices;

namespace Novolis.Raylib.Scene;

/// <summary>Optional GPU H.264 encoder that reads the packed NV12 texture.</summary>
internal static unsafe class SceneNvenc
{
    const string Library = "novolis_scene_nvenc";
    static readonly Lazy<bool> Available = new(Probe);

    internal static bool IsAvailable => Available.Value;

    static bool Probe()
    {
        try
        {
            return NativeLibrary.TryLoad(Library, typeof(SceneNvenc).Assembly, null, out _)
                && novolis_scene_nvenc_available() != 0;
        }
        catch (Exception)
        {
            return false;
        }
    }

    internal static Session? TryOpen(int width, int height, int fps)
    {
        if (!IsAvailable)
            return null;

        var err = stackalloc byte[256];
        void* encoder;
        try
        {
            if (novolis_scene_nvenc_open(width, height, fps, &encoder, err, 256) != 0 || encoder == null)
                return null;
        }
        catch (Exception)
        {
            return null;
        }

        return new Session(encoder);
    }

    internal sealed class Session : IDisposable
    {
        void* encoder;

        internal Session(void* encoder) => this.encoder = encoder;

        internal void Copy(uint texture, int slot)
        {
            ObjectDisposedException.ThrowIf(encoder == null, this);
            var err = stackalloc byte[256];
            if (novolis_scene_nvenc_copy(encoder, texture, slot, err, 256) != 0)
                throw new IOException(SceneNvenc.Error(err));
        }

        internal ReadOnlySpan<byte> Encode(int slot)
        {
            ObjectDisposedException.ThrowIf(encoder == null, this);
            var err = stackalloc byte[256];
            byte* packet;
            int size;
            if (novolis_scene_nvenc_encode(encoder, slot, &packet, &size, err, 256) != 0)
                throw new IOException(SceneNvenc.Error(err));
            return packet == null || size <= 0 ? [] : new ReadOnlySpan<byte>(packet, size);
        }

        internal ReadOnlySpan<byte> Flush()
        {
            ObjectDisposedException.ThrowIf(encoder == null, this);
            var err = stackalloc byte[256];
            byte* packet;
            int size;
            if (novolis_scene_nvenc_flush(encoder, &packet, &size, err, 256) != 0)
                throw new IOException(SceneNvenc.Error(err));
            return packet == null || size <= 0 ? [] : new ReadOnlySpan<byte>(packet, size);
        }

        public void Dispose()
        {
            if (encoder == null)
                return;
            novolis_scene_nvenc_close(encoder);
            encoder = null;
        }
    }

    static string Error(byte* err)
    {
        var text = Marshal.PtrToStringUTF8((nint)err);
        return string.IsNullOrWhiteSpace(text) ? "NVENC encode failed" : text;
    }

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    static extern int novolis_scene_nvenc_available();

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    static extern int novolis_scene_nvenc_open(int width, int height, int fps, void** encoder, byte* err, int errLen);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    static extern int novolis_scene_nvenc_copy(void* encoder, uint texture, int slot, byte* err, int errLen);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    static extern int novolis_scene_nvenc_encode(void* encoder, int slot, byte** packet, int* packetSize, byte* err, int errLen);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    static extern int novolis_scene_nvenc_flush(void* encoder, byte** packet, int* packetSize, byte* err, int errLen);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    static extern void novolis_scene_nvenc_close(void* encoder);
}
