namespace Chuvadi.Barcodes;

/// <summary>FNC1 use in a Data Matrix symbol.</summary>
public enum DataMatrixFnc1Mode
{
    /// <summary>No FNC1. U+001D (GS) is ordinary data.</summary>
    None,

    /// <summary>FNC1 in first position: the data is a GS1 element string. U+001D (GS) marks a separator after a variable-length element and is written as FNC1. The element strings are not checked.</summary>
    Gs1,

    /// <summary>FNC1 in second position, after an application indicator (AIM). U+001D is ordinary data.</summary>
    Aim,
}
