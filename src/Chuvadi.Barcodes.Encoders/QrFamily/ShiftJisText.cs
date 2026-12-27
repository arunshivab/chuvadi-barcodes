using System;
using System.Text;

namespace Chuvadi.Barcodes.Encoders.QrFamily;

/// <summary>Strict Shift JIS (Windows code page 932) conversion and the Kanji-mode compaction.</summary>
/// <remarks>
/// Kanji mode (Thonky tutorial, "Kanji Mode Encoding"): a double-byte code in 0x8140–0x9FFC has
/// 0x8140 subtracted, one in 0xE040–0xEBBF has 0xC140 subtracted; the result's high byte × 0xC0
/// plus its low byte is written in 13 bits. Code page 932 comes from the BCL's
/// <see cref="CodePagesEncodingProvider"/>, used directly so no process-wide registration happens.
/// </remarks>
internal static class ShiftJisText
{
    private static readonly Encoding Strict =
        CodePagesEncodingProvider.Instance.GetEncoding(932, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)
        ?? throw new InvalidOperationException("Code page 932 is not available.");

    /// <summary>Encodes one UTF-16 character; returns false when code page 932 has no mapping for it.</summary>
    public static bool TryEncode(char c, Span<byte> destination, out int written)
    {
        written = 0;
        if (char.IsSurrogate(c))
        {
            return false;
        }

        try
        {
            written = Strict.GetBytes([c], destination);
            return true;
        }
        catch (EncoderFallbackException)
        {
            return false;
        }
    }

    /// <summary>Returns the 13-bit Kanji-mode value for a double-byte code, or -1 when it is outside the Kanji ranges.</summary>
    public static int KanjiValueOfCode(int code)
    {
        int offset;
        if (code >= 0x8140 && code <= 0x9FFC)
        {
            offset = code - 0x8140;
        }
        else if (code >= 0xE040 && code <= 0xEBBF)
        {
            offset = code - 0xC140;
        }
        else
        {
            return -1;
        }

        return ((offset >> 8) * 0xC0) + (offset & 0xFF);
    }

    /// <summary>Returns the 13-bit Kanji-mode value of a character, or -1.</summary>
    public static int KanjiValue(char c)
    {
        Span<byte> buffer = stackalloc byte[4];
        if (!TryEncode(c, buffer, out int written) || written != 2)
        {
            return -1;
        }

        return KanjiValueOfCode((buffer[0] << 8) | buffer[1]);
    }
}
