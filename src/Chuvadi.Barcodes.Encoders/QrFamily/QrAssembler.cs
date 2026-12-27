using System;
using System.Threading;
using Chuvadi.Barcodes.ErrorCorrection;
using Chuvadi.Barcodes.QrFamily;

namespace Chuvadi.Barcodes.Encoders.QrFamily;

/// <summary>Turns a finished data bit stream into a QR Code Model 2 matrix.</summary>
/// <remarks>
/// Steps (Thonky tutorial "Data Encoding", "Error Correction Coding", "Structure Final
/// Message", "Module Placement in Matrix", "Data Masking"): terminator of up to four zero bits,
/// zero bits to a byte boundary, pad codewords 0xEC and 0x11 alternately; data split into the
/// published blocks; check codewords per block; data then check codewords interleaved column by
/// column across blocks; zigzag placement; mask; format and version information.
/// </remarks>
internal static class QrAssembler
{
    public static int DataCapacityBits(int version, QrErrorCorrectionLevel level) =>
        QrVersionFacts.GetBlocks(version, level).DataCodewords * 8;

    /// <summary>Builds the matrix; returns it with the mask used.</summary>
    public static (BitMatrix Matrix, int Mask) Build(BitSink stream, int version, QrErrorCorrectionLevel level, int? fixedMask, CancellationToken cancellationToken)
    {
        BlockLayout layout = QrVersionFacts.GetBlocks(version, level);
        byte[] data = Finish(stream, layout.DataCodewords);
        byte[] interleaved = Interleave(data, layout);

        ModuleGrid template = QrLayout.CreateGrid(version);
        QrLayout.PlaceCodewords(template, interleaved);
        int versionInfo = version >= 7 ? QrFormatInfo.Version(version) : 0;

        if (fixedMask is int mask)
        {
            return (Masked(template, level, mask, versionInfo).ToMatrix(), mask);
        }

        int bestMask = 0;
        int bestScore = int.MaxValue;
        ModuleGrid? best = null;
        for (int m = 0; m < 8; m++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ModuleGrid candidate = Masked(template, level, m, versionInfo);
            int score = QrPenalty.Score(candidate);
            if (score < bestScore)
            {
                bestScore = score;
                bestMask = m;
                best = candidate;
            }
        }

        return (best!.ToMatrix(), bestMask);
    }

    /// <summary>Adds terminator, bit padding and pad codewords to fill <paramref name="dataCodewords"/>.</summary>
    internal static byte[] Finish(BitSink stream, int dataCodewords)
    {
        int capacity = dataCodewords * 8;
        int terminator = Math.Min(4, capacity - stream.Length);
        stream.Write(0, terminator);
        while (stream.Length % 8 != 0)
        {
            stream.WriteBit(false);
        }

        byte[] data = new byte[dataCodewords];
        byte[] written = stream.ToBytes();
        written.CopyTo(data, 0);
        for (int i = written.Length, k = 0; i < dataCodewords; i++, k++)
        {
            data[i] = k % 2 == 0 ? (byte)0xEC : (byte)0x11;
        }

        return data;
    }

    internal static byte[] Interleave(byte[] data, BlockLayout layout)
    {
        int blocks = layout.BlockCount;
        byte[][] dataBlocks = new byte[blocks][];
        byte[][] checkBlocks = new byte[blocks][];
        int offset = 0;
        for (int b = 0; b < blocks; b++)
        {
            int length = b < layout.ShortBlocks ? layout.ShortBlockData : layout.LongBlockData;
            dataBlocks[b] = data.AsSpan(offset, length).ToArray();
            offset += length;
            checkBlocks[b] = new byte[layout.CheckPerBlock];
            ReedSolomonEncoder.Compute(dataBlocks[b], checkBlocks[b]);
        }

        byte[] result = new byte[layout.TotalCodewords];
        int k = 0;
        int longest = layout.LongBlocks > 0 ? layout.LongBlockData : layout.ShortBlockData;
        for (int column = 0; column < longest; column++)
        {
            for (int b = 0; b < blocks; b++)
            {
                if (column < dataBlocks[b].Length)
                {
                    result[k++] = dataBlocks[b][column];
                }
            }
        }

        for (int column = 0; column < layout.CheckPerBlock; column++)
        {
            for (int b = 0; b < blocks; b++)
            {
                result[k++] = checkBlocks[b][column];
            }
        }

        return result;
    }

    private static ModuleGrid Masked(ModuleGrid template, QrErrorCorrectionLevel level, int mask, int versionInfo)
    {
        ModuleGrid grid = template.Copy();
        QrMasks.Apply(grid, mask);
        QrFormatInfo.WriteFormat(grid, QrFormatInfo.Format(level, mask));
        if (versionInfo != 0)
        {
            QrFormatInfo.WriteVersion(grid, versionInfo);
        }

        return grid;
    }
}
