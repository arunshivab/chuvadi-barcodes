namespace Chuvadi.Barcodes.Decoders.Detection;

/// <summary>Three finders as top-left, top-right and bottom-left (as seen with the y axis down), with a fit score.</summary>
internal sealed record FinderTriple(int TopLeft, int TopRight, int BottomLeft, double Score);
