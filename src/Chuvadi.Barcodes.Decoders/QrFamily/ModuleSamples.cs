using System;

namespace Chuvadi.Barcodes.Decoders.QrFamily;

/// <summary>A square grid of sampled modules, row-major, with an optional "unsure" flag per module.</summary>
internal sealed class ModuleSamples
{
    private readonly bool[] _dark;
    private readonly bool[] _unsure;

    public ModuleSamples(int size)
    {
        Size = size;
        _dark = new bool[size * size];
        _unsure = new bool[size * size];
    }

    public int Size { get; }

    public bool this[int row, int col]
    {
        get => _dark[(row * Size) + col];
        set => _dark[(row * Size) + col] = value;
    }

    public bool IsUnsure(int row, int col) => _unsure[(row * Size) + col];

    public void MarkUnsure(int row, int col) => _unsure[(row * Size) + col] = true;

    public static ModuleSamples FromMatrix(BitMatrix matrix)
    {
        ArgumentNullException.ThrowIfNull(matrix);
        ModuleSamples samples = new(matrix.Width);
        for (int r = 0; r < matrix.Height; r++)
        {
            for (int c = 0; c < matrix.Width; c++)
            {
                samples[r, c] = matrix[c, r];
            }
        }

        return samples;
    }

    /// <summary>Returns the grid mirrored about its main diagonal (row ↔ column).</summary>
    public ModuleSamples Transposed()
    {
        ModuleSamples t = new(Size);
        for (int r = 0; r < Size; r++)
        {
            for (int c = 0; c < Size; c++)
            {
                t[c, r] = this[r, c];
                if (IsUnsure(r, c))
                {
                    t.MarkUnsure(c, r);
                }
            }
        }

        return t;
    }
}
