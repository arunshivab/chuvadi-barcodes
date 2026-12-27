using System;
using System.Threading;
using Chuvadi.Barcodes.ErrorCorrection;
using Chuvadi.Barcodes.QrFamily;

namespace Chuvadi.Barcodes.Encoders.QrFamily;

/// <summary>Builds Micro QR Code matrices.</summary>
/// <remarks>
/// Structure (DENSO WAVE: one finder pattern; inferred from Zint output: separator on the
/// finder's right and lower sides, timing patterns along row 0 and column 0 from index 8,
/// dark on even indexes, 15 format modules in row 8 columns 1–8 then column 8 rows 7–1).
/// Format information: symbol number (3 bits) and mask (2 bits), BCH(15,5) as for QR Code,
/// XORed with 100010001000101 (inferred from Zint, 32/32). Masks 0–3 are the QR conditions
/// 1, 4, 6 and 7 (inferred from Zint, every version/level). Data placement: the QR zigzag
/// with no skipped column (inferred, RS-consistent in every version/level). Automatic mask:
/// with S1 and S2 the dark modules in the right column and bottom row (index 0 excluded),
/// score = 16·min(S1, S2) + max(S1, S2); the highest score wins, the lower mask on a tie
/// (a hypothesis that matched Zint's choice in 300 of 300 random symbols; TRACE U-13).
/// </remarks>
internal static class MicroQrAssembler
{
    public static (BitMatrix Matrix, int Mask) Build(BitSink stream, int version, MicroQrErrorCorrectionLevel level, int? fixedMask, CancellationToken cancellationToken)
    {
        int dataBits = MicroQrFacts.DataBits(version, level);
        int check = MicroQrFacts.CheckCodewords(version, level);
        byte[] data = Finish(stream, dataBits, MicroQrFacts.TerminatorBits(version));
        byte[] checkWords = new byte[check];
        ReedSolomonEncoder.Compute(data, checkWords);

        // Bit stream for placement: dataBits data bits (a final half codeword contributes only its high nibble), then the check codewords.
        BitSink placed = new();
        for (int i = 0; i < dataBits; i++)
        {
            placed.WriteBit(((data[i >> 3] >> (7 - (i & 7))) & 1) != 0);
        }

        foreach (byte b in checkWords)
        {
            placed.Write(b, 8);
        }

        ModuleGrid template = CreateGrid(version);
        QrLayout.PlaceBits(template, placed.ToBytes(), placed.Length, -1);
        int symbolNumber = MicroQrFacts.SymbolNumber(version, level);

        if (fixedMask is int mask)
        {
            return (Masked(template, symbolNumber, mask).ToMatrix(), mask);
        }

        int bestMask = 0;
        int bestScore = -1;
        ModuleGrid? best = null;
        for (int m = 0; m < 4; m++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ModuleGrid candidate = Masked(template, symbolNumber, m);
            int score = EdgeScore(candidate);
            if (score > bestScore)
            {
                bestScore = score;
                bestMask = m;
                best = candidate;
            }
        }

        return (best!.ToMatrix(), bestMask);
    }

    internal static ModuleGrid CreateGrid(int version) => MicroQrStructure.CreateGrid(version);

    internal static int EdgeScore(ModuleGrid grid)
    {
        int n = grid.Size;
        int right = 0;
        int bottom = 0;
        for (int k = 1; k < n; k++)
        {
            right += grid.IsDark(k, n - 1) ? 1 : 0;
            bottom += grid.IsDark(n - 1, k) ? 1 : 0;
        }

        return (16 * Math.Min(right, bottom)) + Math.Max(right, bottom);
    }

    /// <summary>Terminator (up to 2V+1 zero bits), zero bits to a byte boundary, pad codewords 0xEC/0x11 for whole bytes, zeros in a final half codeword.</summary>
    internal static byte[] Finish(BitSink stream, int dataBits, int terminatorBits)
    {
        stream.Write(0, Math.Min(terminatorBits, dataBits - stream.Length));
        while (stream.Length % 8 != 0 && stream.Length < dataBits)
        {
            stream.WriteBit(false);
        }

        int k = 0;
        while (dataBits - stream.Length >= 8)
        {
            stream.Write(k++ % 2 == 0 ? 0xEC : 0x11, 8);
        }

        while (stream.Length < dataBits)
        {
            stream.WriteBit(false);
        }

        byte[] bytes = stream.ToBytes();
        return bytes;
    }

    private static ModuleGrid Masked(ModuleGrid template, int symbolNumber, int mask)
    {
        ModuleGrid grid = template.Copy();
        int condition = MicroQrStructure.MaskCondition(mask);
        int n = grid.Size;
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                if (!grid.IsReserved(i, j) && QrMasks.Flips(condition, i, j))
                {
                    grid.Flip(i, j);
                }
            }
        }

        int format = MicroQrStructure.Format(symbolNumber, mask);
        (int Row, int Col)[] positions = MicroQrStructure.FormatPositions();
        for (int k = 0; k < 15; k++)
        {
            grid.SetColour(positions[k].Row, positions[k].Col, ((format >> (14 - k)) & 1) != 0);
        }

        return grid;
    }
}
