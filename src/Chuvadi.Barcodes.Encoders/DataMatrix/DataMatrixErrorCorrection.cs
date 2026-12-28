using System;

namespace Chuvadi.Barcodes.Encoders.DataMatrix;

/// <summary>Adds the check codewords to a full set of data codewords.</summary>
/// <remarks>
/// Field polynomial x^8 + x^5 + x^3 + x^2 + 1 (301) and first root 2^1: DM-1, "Error correction".
/// Codewords are dealt to the blocks in turn, so the last blocks may be one shorter: settled by
/// decoders, cross-checked with DM-9, chapters 11 and 12 (CLEANROOM.md, G-8). In 144 x 144 the
/// block of the first check codeword is still open (G-3).
/// </remarks>
internal static class DataMatrixErrorCorrection
{
    private static readonly ReedSolomonCode Code = new(301, 1);

    /// <summary>Returns the data codewords followed by their check codewords, in placement order.</summary>
    /// <param name="data">Exactly the size's data codewords.</param>
    /// <param name="size">The symbol size.</param>
    /// <exception cref="ArgumentException"><paramref name="data"/> has another length.</exception>
    public static byte[] Append(ReadOnlySpan<byte> data, DataMatrixSize size)
    {
        if (data.Length != size.DataCodewords)
        {
            throw new ArgumentException($"This size holds {size.DataCodewords} data codewords, not {data.Length}.", nameof(data));
        }

        byte[] all = new byte[size.DataCodewords + size.ErrorCorrectionCodewords];
        data.CopyTo(all);
        byte[] check = new byte[size.CheckPerBlock];
        byte[] blockData = new byte[size.ShortBlockData + 1];
        for (int block = 0; block < size.Blocks; block++)
        {
            int length = 0;
            for (int i = block; i < data.Length; i += size.Blocks)
            {
                blockData[length++] = data[i];
            }

            Code.Compute(blockData.AsSpan(0, length), check);
            for (int i = 0; i < check.Length; i++)
            {
                all[size.DataCodewords + (i * size.Blocks) + block] = check[i];
            }
        }

        return all;
    }
}
