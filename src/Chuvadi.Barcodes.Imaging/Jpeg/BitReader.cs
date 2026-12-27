using System;

namespace Chuvadi.Barcodes.Imaging.Jpeg;

/// <summary>Reads entropy-coded bits, most significant first, removing stuffed zero bytes after 0xFF (T.81 F.1.2.3, F.2.2.5).</summary>
/// <remarks>When a marker is reached the reader stops taking bytes; asking for bits beyond it is an error (strict: Rule 5 B-70 (a)).</remarks>
internal ref struct BitReader
{
    private readonly ReadOnlySpan<byte> _data;
    private int _at;
    private ulong _buffer;
    private int _count;

    public BitReader(ReadOnlySpan<byte> data, int start)
    {
        _data = data;
        _at = start;
        _buffer = 0;
        _count = 0;
        MarkerReached = false;
    }

    /// <summary>Gets the file offset of the next unread byte.</summary>
    public readonly int Position => _at;

    public bool MarkerReached { get; private set; }

    public int Peek(int n)
    {
        if (_count < n)
        {
            Fill();
        }

        return _count >= n ? (int)(_buffer >> (_count - n)) & ((1 << n) - 1) : (int)(_buffer << (n - _count)) & ((1 << n) - 1);
    }

    public void Skip(int n)
    {
        Require(n);
        _count -= n;
    }

    public int ReadBits(int n)
    {
        if (n == 0)
        {
            return 0;
        }

        Require(n);
        _count -= n;
        return (int)(_buffer >> _count) & ((1 << n) - 1);
    }

    /// <summary>RECEIVE then EXTEND (F.2.2.1, F.2.2.4).</summary>
    public int ReceiveExtend(int size)
    {
        if (size == 0)
        {
            return 0;
        }

        int v = ReadBits(size);
        return v < (1 << (size - 1)) ? v - (1 << size) + 1 : v;
    }

    /// <summary>Drops buffered bits and returns the offset of the next byte (start of a marker after a restart interval).</summary>
    public int AlignToMarker()
    {
        _buffer = 0;
        _count = 0;
        MarkerReached = false;
        return _at;
    }

    public void Restart(int at)
    {
        _at = at;
        _buffer = 0;
        _count = 0;
        MarkerReached = false;
    }

    private void Require(int n)
    {
        if (_count >= n)
        {
            return;
        }

        Fill();
        if (_count < n)
        {
            throw ImageDecodingException.At(
                _at >= _data.Length ? ImageDecodingFailure.Truncated : ImageDecodingFailure.CorruptCompressedData,
                _at,
                "Entropy-coded data ended before the scan was complete.");
        }
    }

    /// <summary>Tops the buffer up to at least 57 bits, stopping at a marker or the end of the data.</summary>
    private void Fill()
    {
        while (_count <= 56 && !MarkerReached && _at < _data.Length)
        {
            byte b = _data[_at];
            if (b == 0xFF)
            {
                if (_at + 1 >= _data.Length || _data[_at + 1] != 0x00)
                {
                    MarkerReached = true;
                    return;
                }

                _at += 2;
            }
            else
            {
                _at++;
            }

            _buffer = (_buffer << 8) | b;
            _count += 8;
        }
    }
}
