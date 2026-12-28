using System.Collections.Generic;

namespace Chuvadi.Barcodes.Decoders;

/// <summary>
/// What one read did, counted (internal; for tests and diagnostics, 0.2.0 T1). Every figure is
/// bounded by a limit: candidates grouped per pass by MaxFinderCandidates (L-3), grouping
/// evaluations per pass by MaxGroupingEvaluations (L-10), attempts by MaxSymbolAttempts (L-4),
/// rejections by 16 per allowed attempt, results by MaxResults, and each planned figure by
/// MaxWorkingBytes (L-11).
/// </summary>
internal sealed class ReadStats
{
    /// <summary>Gets one entry per detection pass and per Thorough tile, in the order run.</summary>
    public List<PassStats> Passes { get; } = [];

    /// <summary>Gets the grids decoded (L-4 attempts).</summary>
    public int Attempts { get; internal set; }

    /// <summary>Gets the candidates turned away before any grid was decoded.</summary>
    public int Rejections { get; internal set; }

    /// <summary>Gets the Micro QR finders tried.</summary>
    public int MicroFindersTried { get; internal set; }

    /// <summary>Gets the full-resolution retries run after every first attempt (T2-3, D-045).</summary>
    public int Retries { get; internal set; }

    /// <summary>Gets how many Micro QR finders whose first attempt failed got a second look (T2-4, D-053): the ring-edge walk from inside the core, after every first attempt and full-resolution retry.</summary>
    public int MicroSecondLooks { get; internal set; }

    /// <summary>Gets the QR attempts made by two-finder inference (T2-10, D-060): a third finder placed from two unused ones, after every other attempt.</summary>
    public int PairInferences { get; internal set; }

    /// <summary>Gets the symbols returned.</summary>
    public int Results { get; internal set; }
}

/// <summary>One detection pass or Thorough tile.</summary>
/// <param name="Inverted">Whether light-on-dark symbols were searched.</param>
/// <param name="Local">Whether the threshold was local (mid-range per block) rather than global.</param>
/// <param name="Block">The threshold block size, in pixels.</param>
/// <param name="Tile">Whether this was a full-resolution Thorough tile.</param>
/// <param name="CandidatesFound">Finder candidates found.</param>
/// <param name="CandidatesGrouped">Candidates passed to grouping (at most L-3).</param>
/// <param name="GroupingEvaluations">Pair tests plus triples scored (at most L-10).</param>
/// <param name="ThresholdBytes">Planned bytes of the threshold.</param>
/// <param name="DetectionBytes">Planned bytes of run labelling plus finder detection.</param>
/// <param name="GroupingBytes">Planned bytes of grouping as it ended.</param>
internal readonly record struct PassStats(
    bool Inverted,
    bool Local,
    int Block,
    bool Tile,
    int CandidatesFound,
    int CandidatesGrouped,
    long GroupingEvaluations,
    long ThresholdBytes,
    long DetectionBytes,
    long GroupingBytes);
