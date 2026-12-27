namespace Chuvadi.Barcodes.Encoders;

/// <summary>Why an encode call failed.</summary>
public enum BarcodeEncodingFailure
{
    /// <summary>The data does not fit in the largest symbol allowed by the options.</summary>
    DataTooLong,

    /// <summary>A character cannot be represented in the character set in use.</summary>
    UnencodableCharacter,

    /// <summary>The text holds a UTF-16 surrogate that is not part of a valid pair.</summary>
    LoneSurrogate,

    /// <summary>The symbol version cannot carry a mode the data needs (for example byte mode in Micro QR M1 or M2).</summary>
    ModeNotAllowed,

    /// <summary>The symbology does not offer a requested feature (for example ECI in Micro QR).</summary>
    FeatureNotAllowed,

    /// <summary>A segment's content does not suit its mode.</summary>
    InvalidSegmentContent,
}
