namespace Chuvadi.Barcodes;

/// <summary>FNC1 use in a QR Code symbol.</summary>
public enum QrFnc1Mode
{
    /// <summary>No FNC1.</summary>
    None,

    /// <summary>FNC1 in first position: the data is a GS1 element string. U+001D (GS) marks a separator after a variable-length element.</summary>
    Gs1,

    /// <summary>FNC1 in second position, with an application indicator (AIM).</summary>
    Aim,
}
