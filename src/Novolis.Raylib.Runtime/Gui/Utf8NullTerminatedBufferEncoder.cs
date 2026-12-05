using System.Text;

namespace Novolis.Raylib;

internal static class Utf8NullTerminatedBufferEncoder
{
    internal static bool TryEncode(string? value, Span<byte> buffer, out int byteCount)
    {
        if (string.IsNullOrEmpty(value))
            return TryEncodeEmpty(buffer, out byteCount);

        return TryEncodeText(value, buffer, out byteCount);
    }

    static bool TryEncodeEmpty(Span<byte> buffer, out int byteCount)
    {
        byteCount = 0;
        if (buffer.Length < 1)
            return false;
        buffer[0] = 0;
        byteCount = 1;
        return true;
    }

    static bool TryEncodeText(string value, Span<byte> buffer, out int byteCount)
    {
        byteCount = 0;
        var maxChars = buffer.Length - 1;
        var charCount = Math.Min(value.Length, maxChars);
        var written = Encoding.UTF8.GetBytes(value.AsSpan(0, charCount), buffer);
        if (written >= buffer.Length - 1 && value.Length > charCount)
            return false;

        buffer[written] = 0;
        byteCount = written + 1;
        return true;
    }
}