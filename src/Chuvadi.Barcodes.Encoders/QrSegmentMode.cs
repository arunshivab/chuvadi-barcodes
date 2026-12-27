namespace Chuvadi.Barcodes.Encoders;

/// <summary>The kind of a QR data segment.</summary>
public enum QrSegmentMode
{
    /// <summary>Digits 0–9.</summary>
    Numeric,

    /// <summary>Digits, upper-case A–Z, space and <c>$ % * + - . / :</c>.</summary>
    Alphanumeric,

    /// <summary>Any bytes.</summary>
    Byte,

    /// <summary>Shift JIS double-byte characters in the Kanji ranges.</summary>
    Kanji,

    /// <summary>An ECI designator that changes the interpretation of the following segments.</summary>
    Eci,
}
