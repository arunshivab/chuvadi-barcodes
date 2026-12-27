using System;
using System.Collections.Generic;
using System.Threading;

namespace Chuvadi.Barcodes.Decoders.Detection;

/// <summary>Connected components (8-connected) of "foreground" pixels, built from row runs (Rule 5 B-42, §4b).</summary>
/// <remarks>
/// Each row is split into runs of foreground pixels; a run joins every run of the row above
/// that touches it (overlapping or diagonal), with union–find over run indices (a standard
/// disjoint-set structure with path halving). No per-pixel label array is kept.
/// Working memory (L-11, D-038): runs and components are planned with <see cref="PlannedBytes"/>,
/// an upper bound on what they allocate, and checked against MaxWorkingBytes each time another
/// 65,536 runs or components have been stored.
/// </remarks>
internal static class RunLabeller
{
    /// <summary>Planned bytes per run: four doubling int arrays, all sizes allocated on the way included.</summary>
    internal const long RunBytes = 64;

    /// <summary>
    /// Planned bytes per component: the object (56), its 28-byte dictionary slot times 5 for
    /// prime-table growth, and its list slot (8, times 4 for doubling).
    /// </summary>
    internal const long BlobBytes = 232;

    /// <summary>The number of runs or components between two checks of the memory plan.</summary>
    private const int CheckEvery = 65_536;

    /// <summary>An upper bound on the bytes labelling allocates for this many runs and components.</summary>
    internal static long PlannedBytes(long runs, long blobs) => (RunBytes * runs) + (BlobBytes * blobs);

    /// <summary>Labels the image; foreground = dark (or light when <paramref name="inverted"/>).</summary>
    public static List<Blob> Label(GreyImage image, BlockThreshold threshold, bool inverted, int minArea, ReadLimits limits, CancellationToken cancellationToken) =>
        Label(image, threshold, inverted, minArea, limits, cancellationToken, out _);

    /// <summary>Labels the image and reports the planned working bytes for the structures as they ended.</summary>
    public static List<Blob> Label(GreyImage image, BlockThreshold threshold, bool inverted, int minArea, ReadLimits limits, CancellationToken cancellationToken, out long plannedBytes)
    {
        Runs runs = new();
        int previousFirst = 0;
        int previousCount = 0;
        int width = image.Width;
        for (int y = 0; y < image.Height; y++)
        {
            if ((y & 63) == 0)
            {
                cancellationToken.ThrowIfCancellationRequested();
            }

            ReadOnlySpan<byte> row = image.Row(y);
            ReadOnlySpan<byte> blockRow = threshold.BlockRow(y);
            int first = runs.Count;
            int start = -1;
            for (int b = 0; b < blockRow.Length; b++)
            {
                int t = blockRow[b];
                int x1 = Math.Min(width, (b + 1) * threshold.PixelsPerBlock);
                for (int x = b * threshold.PixelsPerBlock; x < x1; x++)
                {
                    bool foreground = inverted ? row[x] >= t : row[x] < t;
                    if (foreground)
                    {
                        if (start < 0)
                        {
                            start = x;
                        }
                    }
                    else if (start >= 0)
                    {
                        runs.Add(start, x - 1, y);
                        start = -1;
                    }
                }
            }

            if (start >= 0)
            {
                runs.Add(start, width - 1, y);
            }

            // Re-check the memory plan each time another 65,536 runs have been stored (L-11).
            if ((runs.Count >> 16) != (first >> 16))
            {
                limits.RequireWorkingBytes(PlannedBytes(runs.Count + CheckEvery, 0));
            }

            // Join with touching runs of the previous row (both lists are sorted by x).
            int p = previousFirst;
            int pEnd = previousFirst + previousCount;
            for (int r = first; r < runs.Count; r++)
            {
                while (p < pEnd && runs.End[p] < runs.Start[r] - 1)
                {
                    p++;
                }

                for (int q = p; q < pEnd && runs.Start[q] <= runs.End[r] + 1; q++)
                {
                    Union(runs.Parent, r, q);
                }
            }

            previousFirst = first;
            previousCount = runs.Count - first;
        }

        Dictionary<int, Blob> blobs = [];
        for (int r = 0; r < runs.Count; r++)
        {
            int root = Find(runs.Parent, r);
            if (!blobs.TryGetValue(root, out Blob? blob))
            {
                if (blobs.Count % CheckEvery == 0)
                {
                    limits.RequireWorkingBytes(PlannedBytes(runs.Count, blobs.Count + CheckEvery));
                }

                blob = new Blob();
                blobs[root] = blob;
            }

            int s0 = runs.Start[r];
            int e0 = runs.End[r];
            int length = e0 - s0 + 1;
            blob.Area += length;
            blob.SumX += length * ((s0 + e0 + 1) / 2.0);
            blob.SumY += length * (runs.Row[r] + 0.5);
            blob.MinX = Math.Min(blob.MinX, s0);
            blob.MaxX = Math.Max(blob.MaxX, e0);
            blob.MinY = Math.Min(blob.MinY, runs.Row[r]);
            blob.MaxY = Math.Max(blob.MaxY, runs.Row[r]);
        }

        List<Blob> result = [];
        foreach (Blob blob in blobs.Values)
        {
            if (blob.Area >= minArea)
            {
                result.Add(blob);
            }
        }

        plannedBytes = PlannedBytes(runs.Count, blobs.Count);

        // Deterministic order regardless of dictionary layout.
        result.Sort((a, b) => a.MinY != b.MinY ? a.MinY.CompareTo(b.MinY) : a.MinX != b.MinX ? a.MinX.CompareTo(b.MinX) : a.Area.CompareTo(b.Area));
        return result;
    }

    public static bool Foreground(byte value, byte threshold, bool inverted) => inverted ? value >= threshold : value < threshold;

    private static int Find(int[] parent, int i)
    {
        while (parent[i] != i)
        {
            parent[i] = parent[parent[i]];
            i = parent[i];
        }

        return i;
    }

    private static void Union(int[] parent, int a, int b)
    {
        int ra = Find(parent, a);
        int rb = Find(parent, b);
        if (ra != rb)
        {
            if (ra < rb)
            {
                parent[rb] = ra;
            }
            else
            {
                parent[ra] = rb;
            }
        }
    }

    /// <summary>Growable run arrays (start, end, row, union–find parent).</summary>
    private sealed class Runs
    {
        public int[] Start { get; private set; } = new int[1024];

        public int[] End { get; private set; } = new int[1024];

        public int[] Row { get; private set; } = new int[1024];

        public int[] Parent { get; private set; } = new int[1024];

        public int Count { get; private set; }

        public void Add(int start, int end, int row)
        {
            if (Count == Start.Length)
            {
                int size = Start.Length * 2;
                Start = Grow(Start, size);
                End = Grow(End, size);
                Row = Grow(Row, size);
                Parent = Grow(Parent, size);
            }

            Start[Count] = start;
            End[Count] = end;
            Row[Count] = row;
            Parent[Count] = Count;
            Count++;
        }

        private static int[] Grow(int[] array, int size)
        {
            int[] grown = new int[size];
            array.CopyTo(grown, 0);
            return grown;
        }
    }
}
