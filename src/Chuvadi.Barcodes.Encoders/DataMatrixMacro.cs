namespace Chuvadi.Barcodes.Encoders;

/// <summary>The message header and trailer a Data Matrix symbol can carry as one codeword.</summary>
public enum DataMatrixMacro
{
    /// <summary>No macro.</summary>
    None,

    /// <summary>The format 05 header and trailer. Pass only the data between them; a reader puts them back.</summary>
    Macro05,

    /// <summary>The format 06 header and trailer. Pass only the data between them; a reader puts them back.</summary>
    Macro06,
}
