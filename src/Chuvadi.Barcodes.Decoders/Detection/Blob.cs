namespace Chuvadi.Barcodes.Decoders.Detection;

/// <summary>A connected component of same-polarity pixels.</summary>
internal sealed class Blob
{
    public long Area { get; set; }

    public double SumX { get; set; }

    public double SumY { get; set; }

    public int MinX { get; set; } = int.MaxValue;

    public int MaxX { get; set; } = int.MinValue;

    public int MinY { get; set; } = int.MaxValue;

    public int MaxY { get; set; } = int.MinValue;

    public double CentreX => SumX / Area;

    public double CentreY => SumY / Area;

    public int Width => MaxX - MinX + 1;

    public int Height => MaxY - MinY + 1;
}
