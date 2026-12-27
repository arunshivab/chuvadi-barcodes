using System;
using System.Globalization;

namespace Chuvadi.Barcodes.QrFamily;

/// <summary>Published per-version facts for QR Code Model 2.</summary>
/// <remarks>
/// Block structure and alignment-pattern centres: Thonky QR tutorial, "Error Correction Code
/// Words and Block Information" and "Alignment Pattern Locations" (read 27 Nov 2026; see
/// docs/design/cleanroom/TRACE.md). The text below was produced from those pages' tables by
/// a script in the author's sandbox and is parsed once at start-up. Total codeword counts are
/// not tabulated: <see cref="QrLayout"/> counts the free modules of each version instead.
/// </remarks>
internal static class QrVersionFacts
{
    // Per level: for each version, "checkPerBlock:blocksxdataPerBlock[+blocksxdataPerBlock]".
    private static readonly string[] BlockText =
    [
        // Level L, versions 1–40.
        "7:1x19 10:1x34 15:1x55 20:1x80 26:1x108 18:2x68 20:2x78 24:2x97 30:2x116 18:2x68+2x69 " +
        "20:4x81 24:2x92+2x93 26:4x107 30:3x115+1x116 22:5x87+1x88 24:5x98+1x99 28:1x107+5x108 30:5x120+1x121 28:3x113+4x114 28:3x107+5x108 " +
        "28:4x116+4x117 28:2x111+7x112 30:4x121+5x122 30:6x117+4x118 26:8x106+4x107 28:10x114+2x115 30:8x122+4x123 30:3x117+10x118 30:7x116+7x117 30:5x115+10x116 " +
        "30:13x115+3x116 30:17x115 30:17x115+1x116 30:13x115+6x116 30:12x121+7x122 30:6x121+14x122 30:17x122+4x123 30:4x122+18x123 30:20x117+4x118 30:19x118+6x119",
        // Level M, versions 1–40.
        "10:1x16 16:1x28 26:1x44 18:2x32 24:2x43 16:4x27 18:4x31 22:2x38+2x39 22:3x36+2x37 26:4x43+1x44 " +
        "30:1x50+4x51 22:6x36+2x37 22:8x37+1x38 24:4x40+5x41 24:5x41+5x42 28:7x45+3x46 28:10x46+1x47 26:9x43+4x44 26:3x44+11x45 26:3x41+13x42 " +
        "26:17x42 28:17x46 28:4x47+14x48 28:6x45+14x46 28:8x47+13x48 28:19x46+4x47 28:22x45+3x46 28:3x45+23x46 28:21x45+7x46 28:19x47+10x48 " +
        "28:2x46+29x47 28:10x46+23x47 28:14x46+21x47 28:14x46+23x47 28:12x47+26x48 28:6x47+34x48 28:29x46+14x47 28:13x46+32x47 28:40x47+7x48 28:18x47+31x48",
        // Level Q, versions 1–40.
        "13:1x13 22:1x22 18:2x17 26:2x24 18:2x15+2x16 24:4x19 18:2x14+4x15 22:4x18+2x19 20:4x16+4x17 24:6x19+2x20 " +
        "28:4x22+4x23 26:4x20+6x21 24:8x20+4x21 20:11x16+5x17 30:5x24+7x25 24:15x19+2x20 28:1x22+15x23 28:17x22+1x23 26:17x21+4x22 30:15x24+5x25 " +
        "28:17x22+6x23 30:7x24+16x25 30:11x24+14x25 30:11x24+16x25 30:7x24+22x25 28:28x22+6x23 30:8x23+26x24 30:4x24+31x25 30:1x23+37x24 30:15x24+25x25 " +
        "30:42x24+1x25 30:10x24+35x25 30:29x24+19x25 30:44x24+7x25 30:39x24+14x25 30:46x24+10x25 30:49x24+10x25 30:48x24+14x25 30:43x24+22x25 30:34x24+34x25",
        // Level H, versions 1–40.
        "17:1x9 28:1x16 22:2x13 16:4x9 22:2x11+2x12 28:4x15 26:4x13+1x14 26:4x14+2x15 24:4x12+4x13 28:6x15+2x16 " +
        "24:3x12+8x13 28:7x14+4x15 22:12x11+4x12 24:11x12+5x13 24:11x12+7x13 30:3x15+13x16 28:2x14+17x15 28:2x14+19x15 26:9x13+16x14 28:15x15+10x16 " +
        "30:19x16+6x17 24:34x13 30:16x15+14x16 30:30x16+2x17 30:22x15+13x16 30:33x16+4x17 30:12x15+28x16 30:11x15+31x16 30:19x15+26x16 30:23x15+25x16 " +
        "30:23x15+28x16 30:19x15+35x16 30:11x15+46x16 30:59x16+1x17 30:22x15+41x16 30:2x15+64x16 30:24x15+46x16 30:42x15+32x16 30:10x15+67x16 30:20x15+61x16",
    ];

    // Alignment pattern centre coordinates for versions 2–40, one version per '|'.
    private const string AlignmentText =
        "6,18|6,22|6,26|6,30|6,34|6,22,38|6,24,42|6,26,46" +
        "|6,28,50|6,30,54|6,32,58|6,34,62|6,26,46,66|6,26,48,70|6,26,50,74|6,30,54,78" +
        "|6,30,56,82|6,30,58,86|6,34,62,90|6,28,50,72,94|6,26,50,74,98|6,30,54,78,102|6,28,54,80,106|6,32,58,84,110" +
        "|6,30,58,86,114|6,34,62,90,118|6,26,50,74,98,122|6,30,54,78,102,126|6,26,52,78,104,130|6,30,56,82,108,134|6,34,60,86,112,138|6,30,58,86,114,142" +
        "|6,34,62,90,118,146|6,30,54,78,102,126,150|6,24,50,76,102,128,154|6,28,54,80,106,132,158|6,32,58,84,110,136,162|6,26,54,82,110,138,166|6,30,58,86,114,142,170";

    private static readonly BlockLayout[,] Blocks = ParseBlocks();
    private static readonly int[][] AlignmentCentres = ParseAlignment();

    /// <summary>Returns the block structure for a version and level.</summary>
    public static BlockLayout GetBlocks(int version, QrErrorCorrectionLevel level) =>
        Blocks[version - 1, (int)level];

    /// <summary>Returns the alignment-pattern centre coordinates (rows and columns) for a version; empty for version 1.</summary>
    public static ReadOnlySpan<int> GetAlignmentCentres(int version) =>
        version == 1 ? [] : AlignmentCentres[version - 2];

    private static BlockLayout[,] ParseBlocks()
    {
        BlockLayout[,] result = new BlockLayout[40, 4];
        for (int level = 0; level < 4; level++)
        {
            string[] entries = BlockText[level].Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int v = 0; v < 40; v++)
            {
                string[] head = entries[v].Split(':');
                int check = int.Parse(head[0], CultureInfo.InvariantCulture);
                string[] groups = head[1].Split('+');
                (int count1, int data1) = ParseGroup(groups[0]);
                (int count2, int data2) = groups.Length > 1 ? ParseGroup(groups[1]) : (0, 0);
                result[v, level] = new BlockLayout(check, count1, data1, count2, data2);
            }
        }

        return result;
    }

    private static (int Count, int Data) ParseGroup(string text)
    {
        string[] parts = text.Split('x');
        return (int.Parse(parts[0], CultureInfo.InvariantCulture), int.Parse(parts[1], CultureInfo.InvariantCulture));
    }

    private static int[][] ParseAlignment()
    {
        string[] versions = AlignmentText.Split('|');
        int[][] result = new int[versions.Length][];
        for (int i = 0; i < versions.Length; i++)
        {
            string[] values = versions[i].Split(',');
            result[i] = new int[values.Length];
            for (int j = 0; j < values.Length; j++)
            {
                result[i][j] = int.Parse(values[j], CultureInfo.InvariantCulture);
            }
        }

        return result;
    }
}

/// <summary>Reed–Solomon block structure of one version and level.</summary>
/// <param name="CheckPerBlock">Check codewords in every block.</param>
/// <param name="ShortBlocks">Number of blocks in the first group.</param>
/// <param name="ShortBlockData">Data codewords in each first-group block.</param>
/// <param name="LongBlocks">Number of blocks in the second group (one more data codeword each).</param>
/// <param name="LongBlockData">Data codewords in each second-group block.</param>
internal readonly record struct BlockLayout(int CheckPerBlock, int ShortBlocks, int ShortBlockData, int LongBlocks, int LongBlockData)
{
    /// <summary>Gets the number of blocks.</summary>
    public int BlockCount => ShortBlocks + LongBlocks;

    /// <summary>Gets the total number of data codewords.</summary>
    public int DataCodewords => (ShortBlocks * ShortBlockData) + (LongBlocks * LongBlockData);

    /// <summary>Gets the total number of codewords, data and check.</summary>
    public int TotalCodewords => DataCodewords + (BlockCount * CheckPerBlock);
}
