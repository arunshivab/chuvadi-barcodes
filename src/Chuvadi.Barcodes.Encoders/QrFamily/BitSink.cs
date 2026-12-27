using System;

namespace Chuvadi.Barcodes.Encoders.QrFamily;

/// <summary>An append-only bit string, most significant bit first.</summary>
internal sealed class BitSink
{
    private byte[] _bytes = new byte[64];

    public int Length { get; private set; }

    public void Write(int value, int bitCount)
    {
        for (int i = bitCount - 1; i >= 0; i--)
        {
            WriteBit(((value >> i) & 1) != 0);
        }
    }

    public void WriteBit(bool one)
    {
        if ((Length >> 3) >= _bytes.Length)
        {
            Array.Resize(ref _bytes, _bytes.Length * 2);
        }

        if (one)
        {
            _bytes[Length >> 3] |= (byte)(0x80 >> (Length & 7));
        }

        Length++;
    }

    /// <summary>Returns the bits as whole bytes; a partial last byte is padded with zero bits.</summary>
    public byte[] ToBytes() => _bytes.AsSpan(0, (Length + 7) >> 3).ToArray();
}
