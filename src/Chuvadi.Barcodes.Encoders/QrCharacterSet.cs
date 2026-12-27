namespace Chuvadi.Barcodes.Encoders;

/// <summary>How the text overloads of the QR encoders turn characters into bytes.</summary>
public enum QrCharacterSet
{
    /// <summary>ISO-8859-1 with no ECI when every character fits; otherwise UTF-8 with ECI 26 (QR Code only).</summary>
    Auto,

    /// <summary>ISO-8859-1 only; any other character is an error. No ECI is written (it is the default interpretation).</summary>
    Latin1,

    /// <summary>UTF-8, always with ECI 26 (QR Code only).</summary>
    Utf8,

    /// <summary>Shift JIS (Windows code page 932): Kanji mode for double-byte characters in the Kanji ranges, byte mode otherwise.</summary>
    ShiftJis,
}
