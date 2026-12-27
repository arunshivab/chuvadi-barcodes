namespace Chuvadi.Barcodes.Decoders;

/// <summary>Why <see cref="BarcodeResult.Text"/> is null.</summary>
public enum TextDecodingFailureReason
{
    /// <summary>Bytes that are not valid in the character set in force (see <see cref="TextDecodingFailure.Offset"/>).</summary>
    InvalidBytes = 0,

    /// <summary>An ECI whose character set this library can't decode (see <see cref="TextDecodingFailure.Eci"/>).</summary>
    UnsupportedEci = 1,

    /// <summary>ECI 899: the data is binary by declaration.</summary>
    BinaryData = 2,
}
