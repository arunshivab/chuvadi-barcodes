namespace Chuvadi.Barcodes.Decoders.QrFamily;

/// <summary>Reads a codeword stream most significant bit first.</summary>
internal sealed class StreamBits(byte[] data, int bitLength)
{
    private int _position;

    public int Remaining => bitLength - _position;

    public int Position => _position;

    /// <summary>Reads <paramref name="count"/> bits without consuming them (count ≤ Remaining).</summary>
    public int Peek(int count)
    {
        int saved = _position;
        int value = Read(count);
        _position = saved;
        return value;
    }

    public int Read(int count)
    {
        int value = 0;
        for (int i = 0; i < count; i++)
        {
            int bit = (data[_position >> 3] >> (7 - (_position & 7))) & 1;
            value = (value << 1) | bit;
            _position++;
        }

        return value;
    }
}
