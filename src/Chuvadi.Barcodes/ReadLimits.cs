using System;

namespace Chuvadi.Barcodes;

/// <summary>
/// Safety limits for reading images and symbols. <see cref="Default"/> applies unless a caller
/// passes another instance; <see cref="ForTrustedInput"/> lifts them for input the caller trusts.
/// Single limits are changed with <c>with</c>, e.g. <c>ReadLimits.Default with { MaxPixels = 12_000_000 }</c>;
/// every value must be 1 or more.
/// </summary>
public sealed record ReadLimits
{
    private long _maxPixels;
    private int _maxWidth;
    private int _maxHeight;
    private int _maxFinderCandidates;
    private int _maxSymbolAttempts;
    private int _maxResults;
    private long _maxGroupingEvaluations;
    private long _maxWorkingBytes;
    private int _maxAncillaryChunkBytes;

    private ReadLimits(long maxPixels, int maxWidth, int maxHeight, int maxFinderCandidates, int maxSymbolAttempts, int maxResults, long maxGroupingEvaluations, long maxWorkingBytes, int maxAncillaryChunkBytes)
    {
        MaxPixels = maxPixels;
        MaxWidth = maxWidth;
        MaxHeight = maxHeight;
        MaxFinderCandidates = maxFinderCandidates;
        MaxSymbolAttempts = maxSymbolAttempts;
        MaxResults = maxResults;
        MaxGroupingEvaluations = maxGroupingEvaluations;
        MaxWorkingBytes = maxWorkingBytes;
        MaxAncillaryChunkBytes = maxAncillaryChunkBytes;
    }

    /// <summary>Gets the default limits (D-429, D-431).</summary>
    public static ReadLimits Default { get; } = new(40_000_000, 16_384, 16_384, 256, 64, 32, 131_072, 256L * 1024 * 1024, 16 * 1024 * 1024);

    /// <summary>Gets the largest image allowed, in pixels.</summary>
    public long MaxPixels
    {
        get => _maxPixels;
        init => _maxPixels = Positive(value, nameof(MaxPixels));
    }

    /// <summary>Gets the largest width allowed, in pixels.</summary>
    public int MaxWidth
    {
        get => _maxWidth;
        init => _maxWidth = Positive(value, nameof(MaxWidth));
    }

    /// <summary>Gets the largest height allowed, in pixels.</summary>
    public int MaxHeight
    {
        get => _maxHeight;
        init => _maxHeight = Positive(value, nameof(MaxHeight));
    }

    /// <summary>Gets the most finder-pattern candidates kept per image.</summary>
    public int MaxFinderCandidates
    {
        get => _maxFinderCandidates;
        init => _maxFinderCandidates = Positive(value, nameof(MaxFinderCandidates));
    }

    /// <summary>Gets the most symbol decoding attempts per image.</summary>
    public int MaxSymbolAttempts
    {
        get => _maxSymbolAttempts;
        init => _maxSymbolAttempts = Positive(value, nameof(MaxSymbolAttempts));
    }

    /// <summary>Gets the most results returned per image.</summary>
    public int MaxResults
    {
        get => _maxResults;
        init => _maxResults = Positive(value, nameof(MaxResults));
    }

    /// <summary>Gets the most finder-grouping evaluations (pair tests plus triples scored) per image.</summary>
    public long MaxGroupingEvaluations
    {
        get => _maxGroupingEvaluations;
        init => _maxGroupingEvaluations = Positive(value, nameof(MaxGroupingEvaluations));
    }

    /// <summary>
    /// Gets the most working memory, in bytes, that any one buffer or structure a call builds may
    /// take: image copies, thresholds, decode buffers, and the runs, components, candidates and
    /// groupings of finder detection. Each is planned before it is built (and, for the ones that
    /// grow, again as it grows) and the call throws <see cref="BarcodeLimitExceededException"/>
    /// when a plan passes this limit, whatever the other limits are set to.
    /// </summary>
    public long MaxWorkingBytes
    {
        get => _maxWorkingBytes;
        init => _maxWorkingBytes = Positive(value, nameof(MaxWorkingBytes));
    }

    /// <summary>Gets the largest PNG ancillary chunk accepted, in bytes.</summary>
    public int MaxAncillaryChunkBytes
    {
        get => _maxAncillaryChunkBytes;
        init => _maxAncillaryChunkBytes = Positive(value, nameof(MaxAncillaryChunkBytes));
    }

    /// <summary>Returns limits with no caps beyond what the formats themselves allow.</summary>
    /// <returns>The trusted-input limits.</returns>
    public static ReadLimits ForTrustedInput() =>
        new(long.MaxValue, int.MaxValue, int.MaxValue, 4096, 1024, 1024, 16_777_216, long.MaxValue, int.MaxValue);

    /// <summary>Throws when an image size passes the pixel limits.</summary>
    internal void RequireSize(long width, long height)
    {
        if (width > MaxWidth)
        {
            throw new BarcodeLimitExceededException(nameof(MaxWidth), MaxWidth, width);
        }

        if (height > MaxHeight)
        {
            throw new BarcodeLimitExceededException(nameof(MaxHeight), MaxHeight, height);
        }

        long pixels = width * height;
        if (pixels > MaxPixels)
        {
            throw new BarcodeLimitExceededException(nameof(MaxPixels), MaxPixels, pixels);
        }
    }

    /// <summary>Throws when a planned allocation total passes <see cref="MaxWorkingBytes"/>.</summary>
    internal void RequireWorkingBytes(long planned)
    {
        if (planned > MaxWorkingBytes)
        {
            throw new BarcodeLimitExceededException(nameof(MaxWorkingBytes), MaxWorkingBytes, planned);
        }
    }

    private static int Positive(int value, string name) => value >= 1 ? value : throw new ArgumentOutOfRangeException(name, value, "Limits must be 1 or more.");

    private static long Positive(long value, string name) => value >= 1 ? value : throw new ArgumentOutOfRangeException(name, value, "Limits must be 1 or more.");
}
