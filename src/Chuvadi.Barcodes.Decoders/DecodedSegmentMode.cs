namespace Chuvadi.Barcodes.Decoders;

/// <summary>The data mode of a decoded segment.</summary>
public enum DecodedSegmentMode
{
    /// <summary>Numeric mode: digits.</summary>
    Numeric = 0,

    /// <summary>Alphanumeric mode: digits, capitals, space and <c>$%*+-./:</c>.</summary>
    Alphanumeric = 1,

    /// <summary>Byte mode.</summary>
    Byte = 2,

    /// <summary>Kanji mode: Shift JIS double-byte characters.</summary>
    Kanji = 3,
}
