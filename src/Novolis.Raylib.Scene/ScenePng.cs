using System.Runtime.InteropServices;

namespace Novolis.Raylib.Scene;

internal static class ScenePng
{
    const int PixelFormatR8G8B8A8 = 7;

    [StructLayout(LayoutKind.Sequential)]
    struct Image
    {
        public nint Data;
        public int Width;
        public int Height;
        public int Mipmaps;
        public int Format;
    }

    [DllImport("raylib", CallingConvention = CallingConvention.Cdecl)]
    static extern unsafe byte* ExportImageToMemory(Image image, byte* fileType, out int fileSize);

    [DllImport("raylib", CallingConvention = CallingConvention.Cdecl)]
    static extern void MemFree(nint data);

    public static unsafe byte[] Encode(ReadOnlySpan<byte> bottomUpRgba, int width, int height)
    {
        int stride = checked(width * 4);
        if (bottomUpRgba.Length != checked(stride * height))
            throw new ArgumentException("Expected RGBA buffer", nameof(bottomUpRgba));

        var topDown = new byte[bottomUpRgba.Length];
        for (int y = 0; y < height; y++)
            bottomUpRgba.Slice((height - y - 1) * stride, stride).CopyTo(topDown.AsSpan(y * stride, stride));

        fixed (byte* pixels = topDown)
        fixed (byte* ext = ".png\0"u8)
        {
            var image = new Image
            {
                Data = (nint)pixels,
                Width = width,
                Height = height,
                Mipmaps = 1,
                Format = PixelFormatR8G8B8A8,
            };
            var ptr = ExportImageToMemory(image, ext, out int size);
            if (ptr == null || size <= 0)
                throw new IOException("PNG export failed");
            try
            {
                var png = new byte[size];
                Marshal.Copy((nint)ptr, png, 0, size);
                return png;
            }
            finally
            {
                MemFree((nint)ptr);
            }
        }
    }

    public static void Write(string path, ReadOnlySpan<byte> bottomUpRgba, int width, int height) =>
        File.WriteAllBytes(path, Encode(bottomUpRgba, width, height));
}
