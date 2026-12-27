namespace Chuvadi.Barcodes;

/// <summary>The four error-correction levels of QR Code Model 2.</summary>
public enum QrErrorCorrectionLevel
{
    /// <summary>Level L: about 7% of codewords can be restored.</summary>
    L,

    /// <summary>Level M: about 15% of codewords can be restored.</summary>
    M,

    /// <summary>Level Q: about 25% of codewords can be restored.</summary>
    Q,

    /// <summary>Level H: about 30% of codewords can be restored.</summary>
    H,
}
