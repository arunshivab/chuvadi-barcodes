namespace Chuvadi.Barcodes.Decoders;

/// <summary>A point in input-pixel coordinates (x right, y down; pixel centres at +0.5).</summary>
/// <param name="X">Horizontal coordinate.</param>
/// <param name="Y">Vertical coordinate.</param>
public readonly record struct ImagePoint(double X, double Y);
