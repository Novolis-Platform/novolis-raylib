using Novolis.Raylib.Interop;

namespace Novolis.Raylib.Rendering;

internal static class ScreenFramebufferRgbaCopier
{
    private const int BytesPerRgbaPixel = 4;

    internal static bool TryCopyImage(
        Raylib6NativeImage image,
        Span<byte> rgba,
        int width,
        int height)
    {
        if (image.Width <= 0 || image.Height <= 0 || image.Data == 0)
            return false;

        var srcW = image.Width;
        var srcH = image.Height;
        var bytesPerPixel = ScreenFramebufferCapture.GetBytesPerPixelForFormat(image.Format);
        unsafe
        {
            var src = new ReadOnlySpan<byte>((void*)image.Data, srcW * srcH * bytesPerPixel);
            for (var y = 0; y < height; y++)
            {
                var srcY = ScreenFramebufferCapture.MapSourceScanlineY(y, height, srcH);
                var dstRow = y * width * BytesPerRgbaPixel;
                for (var x = 0; x < width; x++)
                {
                    var srcX = ScreenFramebufferCapture.MapSourceColumnX(x, width, srcW);
                    ScreenFramebufferCapture.WriteRgbaPixel(
                        rgba,
                        dstRow + x * BytesPerRgbaPixel,
                        src,
                        srcW,
                        bytesPerPixel,
                        srcX,
                        srcY);
                }
            }
        }

        return true;
    }
}