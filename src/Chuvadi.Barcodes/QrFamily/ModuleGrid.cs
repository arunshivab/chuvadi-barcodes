using System;

namespace Chuvadi.Barcodes.QrFamily;

/// <summary>A square working grid: module colours plus a flag for modules that belong to function patterns.</summary>
internal sealed class ModuleGrid
{
    private readonly byte[] _dark;
    private readonly bool[] _reserved;

    public ModuleGrid(int size)
    {
        Size = size;
        _dark = new byte[size * size];
        _reserved = new bool[size * size];
    }

    private ModuleGrid(int size, byte[] dark, bool[] reserved)
    {
        Size = size;
        _dark = dark;
        _reserved = reserved;
    }

    public int Size { get; }

    public bool IsDark(int row, int col) => _dark[(row * Size) + col] != 0;

    public bool IsReserved(int row, int col) => _reserved[(row * Size) + col];

    /// <summary>Sets a function-pattern module and marks it reserved.</summary>
    public void SetFunction(int row, int col, bool dark)
    {
        int i = (row * Size) + col;
        _dark[i] = dark ? (byte)1 : (byte)0;
        _reserved[i] = true;
    }

    /// <summary>Marks a module reserved without fixing its colour yet (format/version areas).</summary>
    public void Reserve(int row, int col) => _reserved[(row * Size) + col] = true;

    /// <summary>Sets the colour of any module without changing its reserved flag.</summary>
    public void SetColour(int row, int col, bool dark) => _dark[(row * Size) + col] = dark ? (byte)1 : (byte)0;

    /// <summary>Flips a module's colour.</summary>
    public void Flip(int row, int col) => _dark[(row * Size) + col] ^= 1;

    public ModuleGrid Copy() => new(Size, (byte[])_dark.Clone(), (bool[])_reserved.Clone());

    public int CountFree()
    {
        int free = 0;
        foreach (bool r in _reserved)
        {
            if (!r)
            {
                free++;
            }
        }

        return free;
    }

    public int CountDark()
    {
        int dark = 0;
        foreach (byte d in _dark)
        {
            dark += d;
        }

        return dark;
    }

    public BitMatrix ToMatrix() => new(Size, Size, _dark);

    public ReadOnlySpan<byte> Cells => _dark;
}
