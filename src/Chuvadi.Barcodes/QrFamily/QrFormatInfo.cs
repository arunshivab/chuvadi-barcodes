namespace Chuvadi.Barcodes.QrFamily;

/// <summary>Format and version information codewords of QR Code Model 2.</summary>
/// <remarks>
/// Source: Thonky tutorial, "Format and Version Information" (prose): format = 2 level bits +
/// 3 mask bits, extended by a BCH(15,5) remainder with generator 10100110111 and then XORed
/// with 101010000010010; version = 6 bits extended by a BCH(18,6) remainder with generator
/// 1111100100101. Level bits: L 01, M 00, Q 11, H 10. The remainders are computed here by
/// polynomial division over GF(2).
/// </remarks>
internal static class QrFormatInfo
{
    private const int FormatGenerator = 0b10100110111;
    private const int FormatMask = 0b101010000010010;
    private const int VersionGenerator = 0b1111100100101;

    /// <summary>Returns the 15-bit format information (bit 14 first in placement order).</summary>
    public static int Format(QrErrorCorrectionLevel level, int mask)
    {
        int levelBits = level switch
        {
            QrErrorCorrectionLevel.L => 0b01,
            QrErrorCorrectionLevel.M => 0b00,
            QrErrorCorrectionLevel.Q => 0b11,
            _ => 0b10,
        };
        int data = (levelBits << 3) | mask;
        return ((data << 10) | Remainder(data << 10, FormatGenerator, 10)) ^ FormatMask;
    }

    /// <summary>Returns the 18-bit version information for versions 7–40.</summary>
    public static int Version(int version) => (version << 12) | Remainder(version << 12, VersionGenerator, 12);

    /// <summary>Remainder of <paramref name="value"/> divided by <paramref name="generator"/> over GF(2), as a <paramref name="degree"/>-bit number.</summary>
    internal static int Remainder(int value, int generator, int degree)
    {
        int top = 31;
        while (top >= degree)
        {
            if (((value >> top) & 1) != 0)
            {
                value ^= generator << (top - degree);
            }

            top--;
        }

        return value;
    }

    /// <summary>Writes both copies of the 15-bit format information.</summary>
    public static void WriteFormat(ModuleGrid grid, int format)
    {
        for (int copy = 0; copy < 2; copy++)
        {
            (int Row, int Col)[] positions = FormatPositions(grid.Size, copy);
            for (int i = 0; i < 15; i++)
            {
                grid.SetColour(positions[i].Row, positions[i].Col, Bit(format, 14 - i));
            }
        }
    }

    /// <summary>
    /// Module positions of format bits 14 … 0 for one copy. Copy 0, around the top-left finder:
    /// bits 14..9 along row 8 (columns 0..5), bit 8 at column 7, bit 7 at (8, 8), bit 6 at row 7,
    /// bits 5..0 up column 8 (rows 5..0). Copy 1: bits 14..8 up column 8 from the bottom
    /// (rows n−1..n−7), bits 7..0 along row 8 (columns n−8..n−1).
    /// </summary>
    public static (int Row, int Col)[] FormatPositions(int n, int copy)
    {
        (int, int)[] p = new (int, int)[15];
        if (copy == 0)
        {
            int[] rowCols = [0, 1, 2, 3, 4, 5, 7, 8];
            int[] colRows = [7, 5, 4, 3, 2, 1, 0];
            for (int i = 0; i < 8; i++)
            {
                p[i] = (8, rowCols[i]);
            }

            for (int i = 0; i < 7; i++)
            {
                p[8 + i] = (colRows[i], 8);
            }
        }
        else
        {
            for (int i = 0; i < 7; i++)
            {
                p[i] = (n - 1 - i, 8);
            }

            for (int i = 0; i < 8; i++)
            {
                p[7 + i] = (8, n - 8 + i);
            }
        }

        return p;
    }

    /// <summary>Writes both copies of the 18-bit version information (versions 7 and up).</summary>
    public static void WriteVersion(ModuleGrid grid, int versionInfo)
    {
        for (int copy = 0; copy < 2; copy++)
        {
            (int Row, int Col)[] positions = VersionPositions(grid.Size, copy);
            for (int bit = 0; bit < 18; bit++)
            {
                grid.SetColour(positions[bit].Row, positions[bit].Col, Bit(versionInfo, bit));
            }
        }
    }

    /// <summary>Module positions of version bits 0 … 17: bit k at (n − 11 + k mod 3, k / 3) for the bottom-left copy (0), transposed for the top-right copy (1).</summary>
    public static (int Row, int Col)[] VersionPositions(int n, int copy)
    {
        (int, int)[] p = new (int, int)[18];
        for (int bit = 0; bit < 18; bit++)
        {
            int a = bit / 3;
            int b = (bit % 3) + n - 11;
            p[bit] = copy == 0 ? (b, a) : (a, b);
        }

        return p;
    }

    /// <summary>Finds the valid format codeword nearest to <paramref name="raw"/> (Hamming distance).</summary>
    /// <returns>Level, mask and distance; distance 16 if none.</returns>
    public static (QrErrorCorrectionLevel Level, int Mask, int Distance) NearestFormat(int raw)
    {
        (QrErrorCorrectionLevel, int, int) best = (QrErrorCorrectionLevel.M, 0, 16);
        foreach (QrErrorCorrectionLevel level in new[] { QrErrorCorrectionLevel.L, QrErrorCorrectionLevel.M, QrErrorCorrectionLevel.Q, QrErrorCorrectionLevel.H })
        {
            for (int mask = 0; mask < 8; mask++)
            {
                int distance = System.Numerics.BitOperations.PopCount((uint)(Format(level, mask) ^ raw));
                if (distance < best.Item3)
                {
                    best = (level, mask, distance);
                }
            }
        }

        return best;
    }

    /// <summary>Finds the valid version codeword (7–40) nearest to <paramref name="raw"/>.</summary>
    /// <returns>Version and distance; distance 19 if none.</returns>
    public static (int Version, int Distance) NearestVersion(int raw)
    {
        (int, int) best = (0, 19);
        for (int version = 7; version <= 40; version++)
        {
            int distance = System.Numerics.BitOperations.PopCount((uint)(Version(version) ^ raw));
            if (distance < best.Item2)
            {
                best = (version, distance);
            }
        }

        return best;
    }

    private static bool Bit(int value, int index) => ((value >> index) & 1) != 0;
}
