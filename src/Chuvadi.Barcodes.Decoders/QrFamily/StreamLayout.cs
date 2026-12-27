namespace Chuvadi.Barcodes.Decoders.QrFamily;

/// <summary>The field widths of one symbol's bit stream, QR or Micro QR.</summary>
internal sealed class StreamLayout
{
    private readonly int[] _countBits; // numeric, alphanumeric, byte, Kanji

    private StreamLayout(int modeBits, int[] countBits, int terminatorBits, bool micro)
    {
        ModeBits = modeBits;
        _countBits = countBits;
        TerminatorBits = terminatorBits;
        Micro = micro;
    }

    public int ModeBits { get; }

    public int TerminatorBits { get; }

    public bool Micro { get; }

    /// <summary>Gets the character-count width, or −1 where the symbol doesn't offer the mode.</summary>
    public int CountBits(DecodedSegmentMode mode) => _countBits[(int)mode];

    /// <summary>
    /// Micro QR (inferred from Zint output, TRACE §5): mode indicators of V − 1 bits (numeric 0,
    /// alphanumeric 1, byte 2, Kanji 3); counts numeric V + 2, alphanumeric V + 1 (M2 and up),
    /// byte V + 1 (M3 and up), Kanji V (M3 and up); terminator 2V + 1 zero bits.
    /// </summary>
    public static StreamLayout ForMicro(int version) =>
        new(version - 1, [version + 2, version >= 2 ? version + 1 : -1, version >= 3 ? version + 1 : -1, version >= 3 ? version : -1], (2 * version) + 1, true);

    /// <summary>QR Code: 4-bit mode indicators; count widths by version band 1–9, 10–26, 27–40 (S-QR-1).</summary>
    public static StreamLayout ForQr(int version)
    {
        int band = version <= 9 ? 0 : version <= 26 ? 1 : 2;
        int[] counts = band switch
        {
            0 => [10, 9, 8, 8],
            1 => [12, 11, 16, 10],
            _ => [14, 13, 16, 12],
        };
        return new StreamLayout(4, counts, 4, false);
    }
}
