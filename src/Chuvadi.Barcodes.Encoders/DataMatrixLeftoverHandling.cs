namespace Chuvadi.Barcodes.Encoders;

/// <summary>What <see cref="DataMatrixEncoder"/> does with leftovers: characters at the end of an explicit segment that its encodation can't finish there. C40, Text and X12 pack their values in threes, for example.</summary>
public enum DataMatrixLeftoverHandling
{
    /// <summary>Refuses the segments with <see cref="BarcodeEncodingFailure.InvalidSegmentContent"/>. Nothing is drawn.</summary>
    Throw,

    /// <summary>Writes the leftovers in ASCII encodation, as a segment of their own in <see cref="DataMatrixSymbol.Segments"/>. The data is unchanged.</summary>
    WriteInAscii,
}
