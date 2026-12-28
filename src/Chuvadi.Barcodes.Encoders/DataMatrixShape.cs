namespace Chuvadi.Barcodes.Encoders;

/// <summary>Which Data Matrix sizes the encoder may choose from.</summary>
public enum DataMatrixShape
{
    /// <summary>The 24 square sizes, 10×10 to 144×144.</summary>
    Square,

    /// <summary>The 6 rectangular sizes, 8×18 to 16×48.</summary>
    Rectangle,

    /// <summary>Square and rectangular sizes: the smallest area that fits, and the square when two are equal.</summary>
    Any,
}
