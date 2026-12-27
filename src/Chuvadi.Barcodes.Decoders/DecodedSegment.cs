using System;

namespace Chuvadi.Barcodes.Decoders;

/// <summary>One data segment exactly as stored in the symbol.</summary>
public sealed class DecodedSegment
{
    private readonly byte[] _bytes;

    internal DecodedSegment(DecodedSegmentMode mode, int eci, int characterCount, byte[] bytes)
    {
        Mode = mode;
        RawEci = eci;
        CharacterCount = characterCount;
        _bytes = bytes;
    }

    /// <summary>Gets the mode.</summary>
    public DecodedSegmentMode Mode { get; }

    /// <summary>Gets the ECI in force for this segment, or null for none.</summary>
    public int? Eci => RawEci >= 0 ? RawEci : null;

    /// <summary>Gets the ECI in force, or −1 for none (internal working form).</summary>
    internal int RawEci { get; }

    /// <summary>Gets the character count stored in the symbol (Kanji: characters, i.e. byte pairs).</summary>
    public int CharacterCount { get; }

    /// <summary>
    /// Gets the segment's bytes: byte mode as stored; numeric and alphanumeric as their ASCII
    /// characters (GS1: '%' as 0x1D and "%%" as '%'); Kanji as the two Shift JIS bytes of each character.
    /// </summary>
    public ReadOnlyMemory<byte> Bytes => _bytes;
}
