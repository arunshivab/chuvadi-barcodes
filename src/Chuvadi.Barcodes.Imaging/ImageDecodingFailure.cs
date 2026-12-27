namespace Chuvadi.Barcodes.Imaging;

/// <summary>Why an image file could not be read.</summary>
public enum ImageDecodingFailure
{
    /// <summary>The file is neither PNG nor JPEG.</summary>
    UnsupportedFormat,

    /// <summary>The file ends before its structure is complete.</summary>
    Truncated,

    /// <summary>The file signature is wrong.</summary>
    BadSignature,

    /// <summary>A checksum (PNG CRC-32) doesn't match.</summary>
    BadChecksum,

    /// <summary>The structure breaks the format's rules (chunk or marker order, sizes, field values).</summary>
    BadStructure,

    /// <summary>The compressed data is corrupt.</summary>
    CorruptCompressedData,

    /// <summary>A JPEG Huffman table is invalid.</summary>
    BadHuffmanTable,

    /// <summary>The file uses a legal feature these readers don't implement (for example 12-bit or arithmetic-coded JPEG).</summary>
    UnsupportedFeature,

    /// <summary>Data follows the end of a PNG image (after IEND). JPEG data after EOI is not a failure: it is reported as an <see cref="ImageDecodeWarning"/> (Rule 5 T5-16).</summary>
    TrailingData,
}
