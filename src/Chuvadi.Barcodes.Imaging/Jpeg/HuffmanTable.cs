using System;

namespace Chuvadi.Barcodes.Imaging.Jpeg;

/// <summary>A JPEG Huffman decoding table built from a DHT specification.</summary>
/// <remarks>
/// Code generation: ITU-T T.81 Annex C (codes assigned in order of increasing length, each
/// length's codes consecutive, then a left shift). Decoding: the MINCODE / MAXCODE / VALPTR
/// method of F.2.2.3, plus a 9-bit look-up for short codes (derived here: every 9-bit prefix
/// whose leading bits are a complete code maps straight to its value and length).
/// A table whose codes don't fit their lengths (over-subscribed) is rejected.
/// </remarks>
internal sealed class HuffmanTable
{
    private const int LookupBits = 9;

    private readonly int[] _maxCode = new int[18];
    private readonly int[] _minCode = new int[17];
    private readonly int[] _valuePointer = new int[17];
    private readonly byte[] _values;
    private readonly int[] _lookup = new int[1 << LookupBits]; // (length << 8) | value, or -1

    public HuffmanTable(ReadOnlySpan<byte> counts, ReadOnlySpan<byte> values, long offset)
    {
        _values = values.ToArray();
        int code = 0;
        int k = 0;
        Array.Fill(_lookup, -1);
        for (int length = 1; length <= 16; length++)
        {
            int n = counts[length - 1];
            _valuePointer[length] = k;
            _minCode[length] = code;
            for (int i = 0; i < n; i++)
            {
                if (code >= (1 << length))
                {
                    throw ImageDecodingException.At(ImageDecodingFailure.BadHuffmanTable, offset, "Huffman codes over-subscribed.");
                }

                if (length <= LookupBits)
                {
                    int first = code << (LookupBits - length);
                    int span = 1 << (LookupBits - length);
                    for (int j = 0; j < span; j++)
                    {
                        _lookup[first + j] = (length << 8) | _values[k];
                    }
                }

                code++;
                k++;
            }

            _maxCode[length] = n == 0 ? -1 : code - 1;
            code <<= 1;
        }

        _maxCode[17] = int.MaxValue;
    }

    /// <summary>Decodes one value (F.2.2.3).</summary>
    public int Decode(ref BitReader bits)
    {
        int peek = bits.Peek(LookupBits);
        int entry = _lookup[peek];
        if (entry >= 0)
        {
            bits.Skip(entry >> 8);
            return entry & 0xFF;
        }

        int code = bits.ReadBits(LookupBits);
        int length = LookupBits;
        while (true)
        {
            if (code <= _maxCode[length] && _maxCode[length] >= 0 && code >= _minCode[length])
            {
                return _values[_valuePointer[length] + code - _minCode[length]];
            }

            length++;
            if (length > 16)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.CorruptCompressedData, bits.Position, "No Huffman code matches the data.");
            }

            code = (code << 1) | bits.ReadBits(1);
        }
    }
}
