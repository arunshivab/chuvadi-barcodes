namespace Chuvadi.Barcodes.Encoders;

/// <summary>How the text overload of the Data Matrix encoder turns characters into bytes.</summary>
public enum DataMatrixCharacterSet
{
    /// <summary>ISO-8859-1 with no ECI when every character fits; otherwise UTF-8 with ECI 26.</summary>
    Auto,

    /// <summary>ISO-8859-1 only; any other character is an error, never replaced. No ECI is written (it is the default interpretation).</summary>
    Latin1,

    /// <summary>UTF-8, always with ECI 26.</summary>
    Utf8,
}
