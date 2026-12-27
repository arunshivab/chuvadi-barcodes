using System;

namespace Chuvadi.Barcodes.Decoders.Detection;

/// <summary>A threshold per 8 × 8 block (Rule 5 B-41, T5-3; §4b): pixel dark ⇔ value &lt; its block's threshold.</summary>
/// <remarks>
/// <para>
/// Local mode (since T5): each block's threshold is the mid-range, (min + max) / 2, of the 3 × 3
/// blocks around it (24 × 24 pixels). It follows uneven light, a hard shadow edge or blur more
/// closely than a neighbourhood mean, which a nearby bright or dark area pulls off: on the
/// camera benchmark it read more in every condition and less in none (TRACE §15). A local mid-range
/// with a contrast limit is Bernsen's method (ICPR 1986; SOURCES S-RD-7). Where that
/// neighbourhood has almost no contrast (inside a large dark or light area), the block takes
/// the global Otsu threshold instead, so flat areas don't break into noise.
/// </para>
/// <para>
/// Global mode: every block uses the Otsu threshold: the grey level that maximises the
/// between-class variance of the histogram (Otsu, IEEE Trans. SMC 9(1), 1979; written from
/// the paper's criterion).
/// </para>
/// </remarks>
internal sealed class BlockThreshold
{
    /// <summary>Block side in pixels. Chosen on the tuning corpus (TRACE §14, R-8): 4–16 read within 8 of 128 cases of each other; 8 is within 2 of the best, needs the fewest corrections per read, and reads a 12 MP photo about 1.4× faster than 6.</summary>
    public const int BlockSize = 8;

    /// <summary>
    /// Below this local contrast (max − min over 3 × 3 blocks) a block takes the global threshold.
    /// Chosen on the tuning corpus (TRACE §14, R-8) and re-checked for the mid-range rule in T5
    /// (TRACE §15). Larger values switch local thresholding off on low-contrast symbols with large
    /// modules.
    /// </summary>
    private const int MinContrast = 8;

    private readonly byte[] _threshold;
    private readonly byte[] _range;

    private readonly int _pixelsPerBlock;

    private readonly int _blockSize;

    private readonly int _originX;

    private readonly int _originY;

    private BlockThreshold(int blocksX, int blocksY, byte[] threshold, byte[] range, int blockSize, int scale = 1, int originX = 0, int originY = 0)
    {
        _originX = originX;
        _originY = originY;
        BlocksX = blocksX;
        BlocksY = blocksY;
        _threshold = threshold;
        _range = range;
        _blockSize = blockSize;
        _pixelsPerBlock = blockSize * scale;
    }

    /// <summary>Gets the block side in pixels of the image these thresholds address.</summary>
    public int PixelsPerBlock => _pixelsPerBlock;

    public int BlocksX { get; }

    public int BlocksY { get; }

    public static long PlannedBytes(int width, int height, int blockSize = BlockSize)
    {
        // Per block: minimum, maximum, threshold and range, one byte each.
        long blocks = (long)((width + blockSize - 1) / blockSize) * ((height + blockSize - 1) / blockSize);
        return blocks * 4;
    }

    /// <summary>
    /// Returns the same thresholds addressed in pixels of an image <paramref name="scale"/> times
    /// larger, so the reduced copy's thresholds serve the full-resolution image (Rule 5 §4b: no
    /// second full-resolution pass). A box reduction pulls each block's minimum and maximum
    /// towards its mean by about the same amount, so the mid-range moves by a few grey levels at
    /// most, well inside the module contrast the reader needs anyway (T5-3).
    /// </summary>
    public BlockThreshold Scaled(int scale) => scale == 1 ? this : new BlockThreshold(BlocksX, BlocksY, _threshold, _range, _blockSize, scale);

    /// <summary>
    /// Returns the same thresholds addressed in the pixels of a larger image in which this image is
    /// the tile at (<paramref name="originX"/>, <paramref name="originY"/>) (Thorough's tiles, T5-12).
    /// Pixels outside the tile take the nearest edge block.
    /// </summary>
    public BlockThreshold At(int originX, int originY) => originX == 0 && originY == 0 ? this : new BlockThreshold(BlocksX, BlocksY, _threshold, _range, _blockSize, _pixelsPerBlock / _blockSize, originX, originY);

    public byte Threshold(int x, int y) => _threshold[Index(x, y)];

    /// <summary>Gets the thresholds of the block row containing image row <paramref name="y"/>, one per block.</summary>
    public ReadOnlySpan<byte> BlockRow(int y) => _threshold.AsSpan((y / _pixelsPerBlock) * BlocksX, BlocksX);

    /// <summary>Gets the local contrast (max − min over the 3 × 3-block neighbourhood) at a pixel.</summary>
    public byte Range(int x, int y) => _range[Index(x, y)];

    private int Index(int x, int y) =>
        (Math.Clamp((y - _originY) / _pixelsPerBlock, 0, BlocksY - 1) * BlocksX) + Math.Clamp((x - _originX) / _pixelsPerBlock, 0, BlocksX - 1);

    /// <summary>Computes the thresholds: local (mid-range) or global (Otsu), with blocks of <paramref name="blockSize"/> pixels.</summary>
    public static BlockThreshold Compute(GreyImage image, bool local, int blockSize = BlockSize)
    {
        int bx = (image.Width + blockSize - 1) / blockSize;
        int by = (image.Height + blockSize - 1) / blockSize;
        byte[] minimum = new byte[bx * by];
        byte[] maximum = new byte[bx * by];
        Array.Fill(minimum, (byte)255);
        Span<int> histogram = stackalloc int[256];
        histogram.Clear();
        for (int y = 0; y < image.Height; y++)
        {
            ReadOnlySpan<byte> row = image.Row(y);
            int rowBase = (y / blockSize) * bx;
            for (int b = 0; b < bx; b++)
            {
                int x0 = b * blockSize;
                int x1 = Math.Min(row.Length, x0 + blockSize);
                int lo = minimum[rowBase + b];
                int hi = maximum[rowBase + b];
                for (int x = x0; x < x1; x++)
                {
                    int v = row[x];
                    lo = v < lo ? v : lo;
                    hi = v > hi ? v : hi;
                    histogram[v]++;
                }

                minimum[rowBase + b] = (byte)lo;
                maximum[rowBase + b] = (byte)hi;
            }
        }

        byte otsu = Otsu(histogram);
        byte[] threshold = new byte[bx * by];
        byte[] range = new byte[bx * by];
        for (int j = 0; j < by; j++)
        {
            for (int i = 0; i < bx; i++)
            {
                int lo = 255;
                int hi = 0;
                for (int dj = -1; dj <= 1; dj++)
                {
                    for (int di = -1; di <= 1; di++)
                    {
                        int ii = i + di;
                        int jj = j + dj;
                        if (ii >= 0 && jj >= 0 && ii < bx && jj < by)
                        {
                            lo = Math.Min(lo, minimum[(jj * bx) + ii]);
                            hi = Math.Max(hi, maximum[(jj * bx) + ii]);
                        }
                    }
                }

                int at = (j * bx) + i;
                range[at] = (byte)(hi - lo);
                threshold[at] = !local || hi - lo < MinContrast ? otsu : (byte)Math.Clamp((hi + lo + 1) / 2, 1, 255);
            }
        }

        return new BlockThreshold(bx, by, threshold, range, blockSize);
    }

    /// <summary>Otsu's threshold: the t maximising ω0·ω1·(μ0 − μ1)², classes [0, t) and [t, 255].</summary>
    internal static byte Otsu(ReadOnlySpan<int> histogram)
    {
        long total = 0;
        long weighted = 0;
        for (int v = 0; v < 256; v++)
        {
            total += histogram[v];
            weighted += (long)v * histogram[v];
        }

        if (total == 0)
        {
            return 128;
        }

        long below = 0;
        long belowWeighted = 0;
        double best = -1;
        int bestT = 128;
        for (int t = 1; t < 256; t++)
        {
            below += histogram[t - 1];
            belowWeighted += (long)(t - 1) * histogram[t - 1];
            long above = total - below;
            if (below == 0 || above == 0)
            {
                continue;
            }

            double meanBelow = (double)belowWeighted / below;
            double meanAbove = (double)(weighted - belowWeighted) / above;
            double between = (double)below * above * (meanBelow - meanAbove) * (meanBelow - meanAbove);
            if (between > best)
            {
                best = between;
                bestT = t;
            }
        }

        return (byte)bestT;
    }
}
