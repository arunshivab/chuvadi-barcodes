using System;
using System.Linq;
using Chuvadi.Barcodes.Encoders.DataMatrix;

namespace Chuvadi.Barcodes.Encoders.Tests.Support;

/// <summary>Takes codewords out of a finished symbol, and puts damaged ones back.</summary>
internal static class DataMatrixGrid
{
    /// <summary>Returns the data and check codewords of a symbol.</summary>
    public static byte[] Codewords(DataMatrixSymbol symbol)
    {
        DataMatrixSize size = symbol.Size;
        int[] map = DataMatrixPlacement.Create(size.DataRows, size.DataColumns);
        byte[] codewords = new byte[size.DataCodewords + size.ErrorCorrectionCodewords];
        for (int i = 0; i < map.Length; i++)
        {
            (int row, int column) = Math.DivRem(i, size.DataColumns);
            int y = row + 1 + (2 * (row / (size.DataRows / size.RegionsDown)));
            int x = column + 1 + (2 * (column / (size.DataColumns / size.RegionsAcross)));
            if (map[i] >= 0 && symbol.Matrix[x, y])
            {
                codewords[map[i] / 8] |= (byte)(0x80 >> (map[i] % 8));
            }
        }

        return codewords;
    }

    /// <summary>Returns the symbol with half as many codewords of every block changed as it has check codewords: the most a reader can repair.</summary>
    public static BitMatrix DamagedToTheLimit(DataMatrixSymbol symbol, int seed)
    {
        byte[] codewords = Codewords(symbol);
        Random random = new(seed);
        int blocks = symbol.Size.Blocks;
        for (int block = 0; block < blocks; block++)
        {
            int[] positions = [.. Enumerable.Range(0, codewords.Length).Where(i => i % blocks == block)];
            random.Shuffle(positions);
            foreach (int position in positions.Take(symbol.Size.CheckPerBlock / 2))
            {
                codewords[position] ^= (byte)random.Next(1, 256);
            }
        }

        return DataMatrixAssembler.Draw(codewords, symbol.Size);
    }
}
