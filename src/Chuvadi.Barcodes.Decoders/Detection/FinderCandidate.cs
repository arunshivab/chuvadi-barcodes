namespace Chuvadi.Barcodes.Decoders.Detection;

/// <summary>A probable finder pattern: centre and module size in detection-image pixels, and a fit score (lower is better).</summary>
internal sealed record FinderCandidate(double X, double Y, double ModuleSize, double Score);
