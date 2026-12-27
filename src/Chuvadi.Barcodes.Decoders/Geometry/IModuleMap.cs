namespace Chuvadi.Barcodes.Decoders.Geometry;

/// <summary>Maps module-space coordinates (u right, v down; module centres at +0.5) to image pixels.</summary>
internal interface IModuleMap
{
    /// <summary>Maps one point.</summary>
    (double X, double Y) Map(double u, double v);
}
