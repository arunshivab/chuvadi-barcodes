namespace Chuvadi.Barcodes.Decoders.Geometry;

/// <summary>
/// A map moved by a fixed fraction of a module in module space (D-069): the shadow-split retries
/// for small symbols, whose three-finder map can be a fraction of a pixel off.
/// </summary>
/// <param name="inner">The map moved.</param>
/// <param name="du">The move along u, in modules.</param>
/// <param name="dv">The move along v, in modules.</param>
internal sealed class OffsetModuleMap(IModuleMap inner, double du, double dv) : IModuleMap
{
    /// <inheritdoc/>
    public (double X, double Y) Map(double u, double v) => inner.Map(u + du, v + dv);
}
