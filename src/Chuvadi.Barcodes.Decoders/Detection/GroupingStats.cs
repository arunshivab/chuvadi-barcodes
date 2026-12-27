namespace Chuvadi.Barcodes.Decoders.Detection;

/// <summary>What one grouping call used: evaluations (L-10), candidates (L-3) and planned working bytes (L-11).</summary>
/// <param name="Evaluations">Pair tests plus triples scored; never more than MaxGroupingEvaluations.</param>
/// <param name="CandidatesUsed">Candidates grouped; never more than MaxFinderCandidates.</param>
/// <param name="PlannedBytes">The planned bytes for the structures as they ended.</param>
internal readonly record struct GroupingStats(long Evaluations, int CandidatesUsed, long PlannedBytes);
