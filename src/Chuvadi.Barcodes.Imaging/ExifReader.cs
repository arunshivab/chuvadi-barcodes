using System;
using System.Collections.Generic;

namespace Chuvadi.Barcodes.Imaging;

/// <summary>Reads only the Orientation tag from an EXIF (TIFF-structured) block, defensively.</summary>
/// <remarks>
/// Structure: CIPA DC-008 (Exif), 4.5.2 and 4.6.2: byte order "II" or "MM", the value 42, the
/// offset of IFD0 (from the byte-order mark); an IFD is a 2-byte count, 12-byte entries (tag,
/// type, count, value or offset) and the offset of the next IFD. Orientation is tag 274, type
/// SHORT, count 1, values 1–8. Every offset is bounds-checked, each IFD offset is visited at
/// most once, and at most 8 IFDs are walked (Rule 5 B-64a).
/// </remarks>
internal static class ExifReader
{
    private const int MaxIfds = 8;

    /// <summary>Returns the orientation (1–8) and status for a TIFF-structured block.</summary>
    public static (int Orientation, ExifStatus Status) ReadOrientation(ReadOnlySpan<byte> tiff)
    {
        if (tiff.Length < 8)
        {
            return (1, ExifStatus.Malformed);
        }

        bool little;
        if (tiff[0] == 0x49 && tiff[1] == 0x49)
        {
            little = true;
        }
        else if (tiff[0] == 0x4D && tiff[1] == 0x4D)
        {
            little = false;
        }
        else
        {
            return (1, ExifStatus.Malformed);
        }

        if (U16(tiff, 2, little) != 42)
        {
            return (1, ExifStatus.Malformed);
        }

        // Orientation lives in IFD0; later IFDs are walked only to validate the chain.
        long offset = U32(tiff, 4, little);
        HashSet<long> visited = [];
        int orientation = 1;
        for (int ifd = 0; offset != 0; ifd++)
        {
            if (ifd >= MaxIfds || !visited.Add(offset) || offset < 8 || offset + 2 > tiff.Length)
            {
                return (1, ExifStatus.Malformed);
            }

            int count = U16(tiff, (int)offset, little);
            long end = offset + 2 + (12L * count) + 4;
            if (end > tiff.Length)
            {
                return (1, ExifStatus.Malformed);
            }

            for (int e = 0; e < count; e++)
            {
                int entry = (int)offset + 2 + (12 * e);
                if (ifd == 0 && U16(tiff, entry, little) == 274)
                {
                    int type = U16(tiff, entry + 2, little);
                    long valueCount = U32(tiff, entry + 4, little);
                    int value = U16(tiff, entry + 8, little);
                    if (type != 3 || valueCount != 1 || value < 1 || value > 8)
                    {
                        return (1, ExifStatus.Malformed);
                    }

                    orientation = value;
                }
            }

            offset = U32(tiff, (int)(end - 4), little);
        }

        return (orientation, ExifStatus.Ok);
    }

    private static int U16(ReadOnlySpan<byte> b, int at, bool little) =>
        little ? b[at] | (b[at + 1] << 8) : (b[at] << 8) | b[at + 1];

    private static long U32(ReadOnlySpan<byte> b, int at, bool little) =>
        little
            ? (uint)(b[at] | (b[at + 1] << 8) | (b[at + 2] << 16) | (b[at + 3] << 24))
            : (uint)((b[at] << 24) | (b[at + 1] << 16) | (b[at + 2] << 8) | b[at + 3]);
}
