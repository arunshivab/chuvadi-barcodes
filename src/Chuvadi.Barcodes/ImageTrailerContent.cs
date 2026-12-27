using System;

namespace Chuvadi.Barcodes;

/// <summary>
/// What ignored trailing data was recognised as. Phone cameras commonly append data after the main
/// image: a second, smaller JPEG (a preview) and vendor blocks. Recognition is by signature only;
/// the trailing data is never decoded or interpreted.
/// </summary>
[Flags]
public enum ImageTrailerContent
{
    /// <summary>Not recognised.</summary>
    Unknown = 0,

    /// <summary>The trailing data starts with a JPEG start-of-image marker (FF D8 FF): an embedded JPEG.</summary>
    EmbeddedJpeg = 1,

    /// <summary>The trailing data ends with the ASCII signature "SEFT", which some phone cameras put at the end of a vendor trailer block.</summary>
    VendorTrailer = 2,
}
