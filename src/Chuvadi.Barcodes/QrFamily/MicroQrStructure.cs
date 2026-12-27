using System;
using System.Numerics;

namespace Chuvadi.Barcodes.QrFamily;

/// <summary>Micro QR symbol structure shared by the encoder and the reader.</summary>
/// <remarks>
/// Sizes 2V + 9; data bits and check codewords per version and level from S-QR-8/S-QR-9 and
/// Zint output; format information, symbol numbers, the four masks (QR conditions 1, 4, 6, 7),
/// the XOR mask and the format positions inferred from Zint output (TRACE §5, U-11 to U-14).
/// One finder at the top left, timing along row 0 and column 0, no skipped column in placement.
/// </remarks>
internal static class MicroQrStructure
{
    /// <summary>The format XOR mask (inferred from Zint, U-11).</summary>
    public const int FormatMask = 0b100010001000101;

    private static readonly int[] MaskConditionList = [1, 4, 6, 7];

    private static readonly (int Version, MicroQrErrorCorrectionLevel Level)[] Symbols =
    [
        (1, MicroQrErrorCorrectionLevel.DetectionOnly),
        (2, MicroQrErrorCorrectionLevel.L),
        (2, MicroQrErrorCorrectionLevel.M),
        (3, MicroQrErrorCorrectionLevel.L),
        (3, MicroQrErrorCorrectionLevel.M),
        (4, MicroQrErrorCorrectionLevel.L),
        (4, MicroQrErrorCorrectionLevel.M),
        (4, MicroQrErrorCorrectionLevel.Q),
    ];

    private static readonly int[]?[] Orders = new int[]?[5];

    public static int SizeOf(int version) => (2 * version) + 9;

    /// <summary>The QR mask condition used by Micro QR mask 0–3.</summary>
    public static int MaskCondition(int mask) => MaskConditionList[mask];

    public static int DataBits(int version, MicroQrErrorCorrectionLevel level) => (version, level) switch
    {
        (1, MicroQrErrorCorrectionLevel.DetectionOnly) => 20,
        (2, MicroQrErrorCorrectionLevel.L) => 40,
        (2, MicroQrErrorCorrectionLevel.M) => 32,
        (3, MicroQrErrorCorrectionLevel.L) => 84,
        (3, MicroQrErrorCorrectionLevel.M) => 68,
        (4, MicroQrErrorCorrectionLevel.L) => 128,
        (4, MicroQrErrorCorrectionLevel.M) => 112,
        (4, MicroQrErrorCorrectionLevel.Q) => 80,
        _ => -1,
    };

    public static int CheckCodewords(int version, MicroQrErrorCorrectionLevel level) => (version, level) switch
    {
        (1, _) => 2,
        (2, MicroQrErrorCorrectionLevel.L) => 5,
        (2, _) => 6,
        (3, MicroQrErrorCorrectionLevel.L) => 6,
        (3, _) => 8,
        (4, MicroQrErrorCorrectionLevel.L) => 8,
        (4, MicroQrErrorCorrectionLevel.M) => 10,
        _ => 14,
    };

    public static int SymbolNumber(int version, MicroQrErrorCorrectionLevel level) =>
        Array.IndexOf(Symbols, (version, level));

    public static (int Version, MicroQrErrorCorrectionLevel Level) Symbol(int symbolNumber) => Symbols[symbolNumber];

    /// <summary>The 15-bit format codeword: 3-bit symbol number and 2-bit mask, BCH(15,5) as for QR, XOR the Micro QR mask.</summary>
    public static int Format(int symbolNumber, int mask)
    {
        int data = (symbolNumber << 2) | mask;
        return ((data << 10) | QrFormatInfo.Remainder(data << 10, 0b10100110111, 10)) ^ FormatMask;
    }

    /// <summary>Positions of format bits 14 … 0: bits 14..7 along row 8 (columns 1–8), bits 6..0 up column 8 (rows 7–1).</summary>
    public static (int Row, int Col)[] FormatPositions()
    {
        (int, int)[] p = new (int, int)[15];
        for (int k = 0; k < 8; k++)
        {
            p[k] = (8, 1 + k);
        }

        for (int k = 0; k < 7; k++)
        {
            p[8 + k] = (7 - k, 8);
        }

        return p;
    }

    /// <summary>The valid format codeword nearest to <paramref name="raw"/>; distance 16 if none.</summary>
    public static (int SymbolNumber, int Mask, int Distance) NearestFormat(int raw)
    {
        (int, int, int) best = (0, 0, 16);
        for (int s = 0; s < 8; s++)
        {
            for (int m = 0; m < 4; m++)
            {
                int distance = BitOperations.PopCount((uint)(Format(s, m) ^ raw));
                if (distance < best.Item3)
                {
                    best = (s, m, distance);
                }
            }
        }

        return best;
    }

    /// <summary>The function-pattern grid: finder (with separator), timing on row 0 and column 0 from module 8, format area reserved.</summary>
    public static ModuleGrid CreateGrid(int version)
    {
        int n = SizeOf(version);
        ModuleGrid grid = new(n);
        QrLayout.PaintFinder(grid, 0, 0);
        for (int i = 8; i < n; i++)
        {
            bool dark = i % 2 == 0;
            grid.SetFunction(0, i, dark);
            grid.SetFunction(i, 0, dark);
        }

        for (int i = 1; i <= 8; i++)
        {
            grid.Reserve(8, i);
            grid.Reserve(i, 8);
        }

        return grid;
    }

    /// <summary>The data-module order of a version (placement with no skipped column), built once.</summary>
    public static int[] DataModuleOrder(int version)
    {
        int[]? cached = System.Threading.Volatile.Read(ref Orders[version]);
        if (cached is not null)
        {
            return cached;
        }

        int[] built = QrLayout.PlacementOrder(CreateGrid(version), -1);
        System.Threading.Volatile.Write(ref Orders[version], built);
        return built;
    }
}
