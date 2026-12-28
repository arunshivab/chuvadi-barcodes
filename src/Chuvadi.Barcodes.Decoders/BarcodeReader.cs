using System;
using System.Collections.Generic;
using System.Threading;
using Chuvadi.Barcodes.Decoders.Detection;
using Chuvadi.Barcodes.Decoders.Geometry;
using Chuvadi.Barcodes.Decoders.QrFamily;
using Chuvadi.Barcodes.QrFamily;

namespace Chuvadi.Barcodes.Decoders;

/// <summary>Reads QR Code and Micro QR symbols from images.</summary>
/// <remarks>
/// Pipeline (Rule 5 B-40): luminance → block-threshold binarisation → finder components →
/// bounded grouping → homography sampling → format/version information → Reed–Solomon
/// correction → bit-stream parse. Every stage is bounded by <see cref="ReadLimits"/> and checks
/// the token. No symbol in the image is not an error: the result is an empty list.
/// Thread-safe: all state is per call.
/// </remarks>
public static class BarcodeReader
{
    private const long DetectionPixels = 4_000_000;

    // Share of timing-pattern modules that must match before a version is sampled in full.
    private const double TimingAgreement = 0.75;

    /// <summary>The cheap timing gate on the perspective basis, looser than <see cref="TimingAgreement"/> because it has no alignment correction.</summary>
    private const double TimingGate = 0.6;

    /// <summary>The one-walk search (D-067) places the other axis's half-way point from this share of the finder-to-finder line …</summary>
    private const double OneWalkFirst = 0.30;

    /// <summary>… to this share …</summary>
    private const double OneWalkLast = 0.70;

    /// <summary>… in this many steps (1 % each).</summary>
    private const int OneWalkSteps = 40;

    /// <summary>At most this many unused QR finders per pass go to two-finder inference (D-060).</summary>
    private const int PairFinders = 4;

    /// <summary>At most this many two-finder placements are tried per read (D-060), so a damaged or noisy image that leaves many stray finders costs a bounded extra.</summary>
    private const int MaxPairPlacements = 24;

    /// <summary>The two finders of an inferred pair differ in module size by at most this ratio (D-060).</summary>
    private const double PairModuleRatio = 1.35;

    /// <summary>The timing-corrected map is used only when it fits the timing patterns at least this much better than the anchored map (D-058).</summary>
    private const double CorrectionMargin = 0.1;

    /// <summary>
    /// Micro QR maps decoded per placement, at most (Rule 5 F-4, TRACE §15): the affine map and the 16
    /// nearest keystone variants that pass the timing gate. On the camera benchmark 16 lost no read
    /// and 8 lost 7 tilted ones. Worst case 4 placements × 17 maps × 2 decisions = 136 decodes per attempt.
    /// </summary>
    private const int MicroMapsDecoded = 17;

    /// <summary>
    /// The same for M1 (Rule 5 T5-7, TRACE §15). M1 is detection only, two check codewords and nothing
    /// else, so a noise grid that reads as M1 passes about once in 10 million; fewer M1 decodes
    /// keep the worst-case bound below QR's. 4 cost 1 read of 1,280 on the benchmark.
    /// </summary>
    private const int M1MapsDecoded = 4;

    /// <summary>
    /// Candidates turned away before any grid is decoded (a QR triple whose timing patterns fail on
    /// every version, a Micro QR finder with no placement) don't count as attempts (L-4), but at most
    /// this many per allowed attempt are looked at (TRACE §15, Rule 5 T5-2).
    /// </summary>
    private const int RejectionsPerAttempt = 16;

    /// <summary>
    /// The second local pass uses 4-px blocks (T5-12). Thorough always runs it. Normal runs it only
    /// when the 8-px pass found nothing (T5-18, D-933): on the camera corpus that read 104 more of
    /// 5,760 images, mostly blur and uneven light, for about 10 % more time there and no measurable
    /// cost on 12 MP photos, where the first pass usually finds something.
    /// </summary>
    private const int FineBlockSize = 4;

    /// <summary>The half-width, in estimated modules, of the window a candidate is re-measured in (T2-3).</summary>
    private const double RefineWindowModules = 8;

    /// <summary>Thorough's full-resolution tiles: 2,000 pixels square (4 MP, the detection size).</summary>
    private const int TileSide = 2000;

    /// <summary>Tile overlap: a code up to 400 pixels across lies wholly inside some tile; larger codes are found on the reduced copy anyway.</summary>
    private const int TileOverlap = 400;

    /// <summary>Reads every symbol in a luminance image.</summary>
    /// <param name="image">The image.</param>
    /// <param name="options">Options; defaults when null.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The symbols found, top to bottom then left to right by first corner; empty if none.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="image"/> is null.</exception>
    /// <exception cref="BarcodeLimitExceededException">The image passes a limit.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static IReadOnlyList<BarcodeResult> Read(LuminanceImage image, ReadOptions? options = null, CancellationToken cancellationToken = default) =>
        Read(image, options, cancellationToken, null);

    /// <summary>Reads every symbol and, when <paramref name="stats"/> is given, counts what the read did (0.2.0 T1).</summary>
    internal static IReadOnlyList<BarcodeResult> Read(LuminanceImage image, ReadOptions? options, CancellationToken cancellationToken, ReadStats? stats)
    {
        ArgumentNullException.ThrowIfNull(image);
        options ??= new ReadOptions();
        ReadLimits limits = options.Limits ?? ReadLimits.Default;
        limits.RequireSize(image.Width, image.Height);
        cancellationToken.ThrowIfCancellationRequested();
        List<Found> found = [];
        bool qr = (options.Formats & BarcodeFormats.QrCode) != 0;
        bool micro = (options.Formats & BarcodeFormats.MicroQrCode) != 0;
        if (!qr && !micro)
        {
            return [];
        }

        GreyImage full = GreyImage.From(image);
        GreyImage detect = full.Reduced(DetectionPixels, limits);
        Budget budget = new(limits.MaxSymbolAttempts, (int)Math.Min(int.MaxValue, (long)limits.MaxSymbolAttempts * RejectionsPerAttempt));

        // Failed first attempts in images detected on a reduced copy, retried after every first
        // attempt of the read (T2-3, D-045).
        List<Retry> retries = [];

        // Micro QR finders whose first attempt failed, looked at again after the retries (T2-4, D-053).
        List<SecondLook> secondLooks = [];

        // QR finders no triple used, for two-finder inference after everything else (T2-10, D-060).
        List<PairPass> pairPasses = [];

        // Both polarities are searched (T5, T3-13): an inverted symbol is read wherever it is,
        // even when normal symbols were found elsewhere; results never overlap.
        bool[] polarities = options.InvertedInEffect ? [false, true] : [false];
        foreach (bool inverted in polarities)
        {
            // Passes (B-41, T5-3, T5-12, T5-18): local mid-range on 8-px blocks; then 4-px blocks
            // (Thorough always, Normal only if nothing was found); global Otsu only if nothing was
            // found (not in Fast).
            List<(bool Local, int Block)> passes = [(true, BlockThreshold.BlockSize)];
            if (options.Effort != ReadEffort.Fast)
            {
                passes.Add((true, FineBlockSize));
                passes.Add((false, BlockThreshold.BlockSize));
            }

            foreach ((bool local, int block) in passes)
            {
                if (!local && found.Count > 0)
                {
                    break;
                }

                // T5-18: Normal's fine pass is a second look only when the first found nothing.
                if (local && block == FineBlockSize && options.Effort == ReadEffort.Normal && found.Count > 0)
                {
                    continue;
                }

                Search(full, detect, 0, 0, inverted, local, block, tile: false, qr, micro, options, limits, budget, found, retries, secondLooks, pairPasses, stats, cancellationToken);
            }

            // Thorough (B-82, T5-12): when detection ran on a reduced copy, read the full-resolution
            // image again in overlapping tiles, so codes too small for the reduced copy are found.
            // Every tile spends the same attempt budget, so the worst case per image is unchanged.
            if (options.Effort == ReadEffort.Thorough && detect.Scale > 1)
            {
                foreach ((int x, int y, int w, int h) in Tiles(full.Width, full.Height))
                {
                    GreyImage tile = full.Tile(x, y, w, h);
                    Search(full, tile, x, y, inverted, true, BlockThreshold.BlockSize, tile: true, qr, micro, options, limits, budget, found, retries, secondLooks, pairPasses, stats, cancellationToken);
                }
            }
        }

        RunRetries(full, retries, options, limits, budget, found, stats, cancellationToken);
        RunSecondLooks(full, secondLooks, options, limits, budget, found, stats, cancellationToken);
        RunPairInference(full, pairPasses, options, limits, budget, found, stats, cancellationToken);
        found = ReadingOrder(found);
        if (stats is not null)
        {
            stats.Attempts = budget.Attempts;
            stats.Rejections = budget.Rejections;
            stats.Results = found.Count;
        }

        BarcodeResult[] results = new BarcodeResult[found.Count];
        for (int i = 0; i < found.Count; i++)
        {
            results[i] = found[i].Result;
        }

        return results;
    }

    /// <summary>
    /// One detection pass: finders in <paramref name="detect"/> (the reduced copy, or a full-resolution
    /// tile at (<paramref name="originX"/>, <paramref name="originY"/>)), then QR triples and Micro QR
    /// finders sampled in <paramref name="full"/>.
    /// </summary>
    private static void Search(GreyImage full, GreyImage detect, int originX, int originY, bool inverted, bool local, int block, bool tile, bool qr, bool micro, ReadOptions options, ReadLimits limits, Budget budget, List<Found> found, List<Retry> retries, List<SecondLook> secondLooks, List<PairPass> pairPasses, ReadStats? stats, CancellationToken cancellationToken)
    {
        long thresholdBytes = BlockThreshold.PlannedBytes(detect.Width, detect.Height, block);
        limits.RequireWorkingBytes(thresholdBytes);
        BlockThreshold detectThreshold = BlockThreshold.Compute(detect, local, block);
        BlockThreshold fullThreshold = detectThreshold.Scaled(detect.Scale).At(originX, originY);
        cancellationToken.ThrowIfCancellationRequested();
        List<FinderCandidate> detected = FinderDetector.Find(detect, detectThreshold, inverted, limits, cancellationToken, out long detectionBytes);
        GroupingStats grouping = default;
        List<FinderTriple> triples = qr ? FinderGrouper.Group(detected, limits, cancellationToken, out grouping) : [];
        stats?.Passes.Add(new PassStats(inverted, local, block, tile, detected.Count, grouping.CandidatesUsed, grouping.Evaluations, thresholdBytes, detectionBytes, grouping.PlannedBytes));

        // Candidates in full-image pixels from here on.
        int s = detect.Scale;
        List<FinderCandidate> candidates = detected.ConvertAll(c => c with { X = (c.X * s) + originX, Y = (c.Y * s) + originY, ModuleSize = c.ModuleSize * s });
        HashSet<int> used = [];
        foreach (FinderTriple triple in triples)
        {
            if (budget.Exhausted || found.Count >= limits.MaxResults)
            {
                break;
            }

            if (used.Contains(triple.TopLeft) || used.Contains(triple.TopRight) || used.Contains(triple.BottomLeft))
            {
                continue;
            }

            // A finder inside a symbol already read belongs to it (an earlier pass, another tile) or is
            // structure within it: no attempt, no budget spent.
            if (InsideAny(found, Centre(candidates[triple.TopLeft])) || InsideAny(found, Centre(candidates[triple.TopRight])) || InsideAny(found, Centre(candidates[triple.BottomLeft])))
            {
                continue;
            }

            cancellationToken.ThrowIfCancellationRequested();
            Found? result = Attempt(full, fullThreshold, inverted, candidates, triple, 1, options, out bool decoded, cancellationToken);
            budget.Spend(decoded);

            // T2-3: a failed first attempt on a reduced copy gets a full-resolution retry, after
            // every first attempt of the read (D-045).
            if (result is null && s > 1)
            {
                retries.Add(new Retry(fullThreshold, inverted, [candidates[triple.TopLeft], candidates[triple.TopRight], candidates[triple.BottomLeft]], triple.Score));
            }

            if (result is null || Overlaps(found, result))
            {
                continue;
            }

            found.Add(result);
            used.Add(triple.TopLeft);
            used.Add(triple.TopRight);
            used.Add(triple.BottomLeft);
        }

        // T2-10: the QR finders no result used, best first, for two-finder inference (D-060).
        if (qr)
        {
            List<FinderCandidate> free = [];
            for (int i = 0; i < candidates.Count && free.Count < PairFinders; i++)
            {
                if (!used.Contains(i) && !InsideAny(found, Centre(candidates[i])))
                {
                    free.Add(candidates[i]);
                }
            }

            if (free.Count >= 2)
            {
                pairPasses.Add(new PairPass(fullThreshold, inverted, free));
            }
        }

        // Micro QR (B-52): every finder not used by a QR result and not inside one.
        for (int i = 0; micro && i < candidates.Count && i < limits.MaxFinderCandidates; i++)
        {
            if (budget.Exhausted || found.Count >= limits.MaxResults)
            {
                break;
            }

            if (used.Contains(i) || InsideAny(found, (candidates[i].X, candidates[i].Y)))
            {
                continue;
            }

            cancellationToken.ThrowIfCancellationRequested();
            FinderCandidate c = candidates[i];
            (double X, double Y) centre = (c.X, c.Y);
            if (stats is not null)
            {
                stats.MicroFindersTried++;
            }

            Found? result = AttemptMicro(full, fullThreshold, inverted, centre, c.ModuleSize, options, secondLook: false, out bool decoded, cancellationToken);
            budget.Spend(decoded);

            // T2-4: a failed finder may be a squashed, blurred one whose axes the first look got
            // wrong; it gets a second look after every first attempt and retry (D-053).
            if (result is null)
            {
                secondLooks.Add(new SecondLook(fullThreshold, inverted, centre, c.ModuleSize));
            }

            // T2-3, as for QR: recorded for a retry after every first attempt (D-045).
            if (result is null && s > 1)
            {
                retries.Add(new Retry(fullThreshold, inverted, [c], 0));
            }

            if (result is not null && !Overlaps(found, result))
            {
                found.Add(result);
                used.Add(i);
            }
        }
    }

    private static (double X, double Y) Centre(FinderCandidate c) => (c.X, c.Y);

    /// <summary>
    /// The full-resolution retries (0.2.0 T2-3, D-045), run after every first attempt of the read so
    /// they only use budget no first attempt needs. Each retry re-measures its finders in the full
    /// image and attempts again if one of them moved; it is skipped once the budget or
    /// <see cref="ReadLimits.MaxResults"/> is reached, or when a symbol already read covers a finder.
    /// </summary>
    private static void RunRetries(GreyImage full, List<Retry> retries, ReadOptions options, ReadLimits limits, Budget budget, List<Found> found, ReadStats? stats, CancellationToken cancellationToken)
    {
        Dictionary<FinderCandidate, FinderCandidate?> cache = new(ReferenceEqualityComparer.Instance);
        foreach (Retry retry in retries)
        {
            if (budget.Exhausted || found.Count >= limits.MaxResults)
            {
                break;
            }

            if (Array.Exists(retry.Finders, f => InsideAny(found, (f.X, f.Y))))
            {
                continue;
            }

            cancellationToken.ThrowIfCancellationRequested();
            FinderCandidate[] fine = new FinderCandidate[retry.Finders.Length];
            bool moved = false;
            for (int i = 0; i < fine.Length; i++)
            {
                fine[i] = Refine(full, retry.Inverted, retry.Finders[i], cache, limits, cancellationToken);
                moved |= !ReferenceEquals(fine[i], retry.Finders[i]);
            }

            if (!moved)
            {
                continue;
            }

            if (stats is not null)
            {
                stats.Retries++;
            }

            Found? result = fine.Length == 3
                ? Attempt(full, retry.Threshold, retry.Inverted, [.. fine], new FinderTriple(0, 1, 2, retry.Score), 1, options, out bool decoded, cancellationToken)
                : AttemptMicro(full, retry.Threshold, retry.Inverted, (fine[0].X, fine[0].Y), fine[0].ModuleSize, options, secondLook: false, out decoded, cancellationToken);
            budget.Spend(decoded);
            if (result is not null && !Overlaps(found, result))
            {
                found.Add(result);
            }
        }
    }

    /// <summary>
    /// Micro QR second looks (0.2.0 T2-4, D-053), run after the full-resolution retries, so they only
    /// use budget no first attempt or retry needs. Each Micro QR finder whose first attempt failed is
    /// located again with the ring-edge walk (<see cref="MicroQrLocator.RingEdge"/>). A finder is
    /// looked at once: a later entry within 1.5 modules of one already looked at, in the same
    /// polarity, is skipped, as is one inside a symbol already read. Each look spends budget like
    /// any Micro QR attempt (a look with no decode is a rejection), so the worst case per image is
    /// unchanged.
    /// </summary>
    private static void RunSecondLooks(GreyImage full, List<SecondLook> looks, ReadOptions options, ReadLimits limits, Budget budget, List<Found> found, ReadStats? stats, CancellationToken cancellationToken)
    {
        List<SecondLook> done = [];
        foreach (SecondLook look in looks)
        {
            if (budget.Exhausted || found.Count >= limits.MaxResults)
            {
                break;
            }

            if (InsideAny(found, look.Centre) || done.Exists(d => d.Inverted == look.Inverted && Distance(d.Centre, look.Centre) < 1.5 * Math.Max(d.Module, look.Module)))
            {
                continue;
            }

            cancellationToken.ThrowIfCancellationRequested();
            done.Add(look);
            if (stats is not null)
            {
                stats.MicroSecondLooks++;
            }

            Found? result = AttemptMicro(full, look.Threshold, look.Inverted, look.Centre, look.Module, options, secondLook: true, out bool decoded, cancellationToken);
            budget.Spend(decoded);
            if (result is not null && !Overlaps(found, result))
            {
                found.Add(result);
            }
        }
    }

    /// <summary>A Micro QR finder whose first attempt failed (T2-4): its pass's threshold and polarity, its centre and module size in full-image pixels.</summary>
    private sealed record SecondLook(BlockThreshold Threshold, bool Inverted, (double X, double Y) Centre, double Module);

    private sealed record PairPass(BlockThreshold Threshold, bool Inverted, List<FinderCandidate> Free);

    /// <summary>
    /// Two-finder inference (0.2.0 T2-10, D-060), run last, so it only uses budget no first
    /// attempt, retry or second look needs. A hard shadow edge or glare across one finder can hide
    /// it from detection while the other two are found. For each pair of unused finders of similar
    /// module size (ratio at most 1.35) whose distance fits some version, the third finder is
    /// placed where a square symbol puts it: for a diagonal pair, at either end of the other
    /// diagonal; for a side pair, at either side of either finder. Each placement is one QR
    /// attempt, judged by the timing walks and gates like any other, and spends budget like any
    /// other. A pair is tried once across passes (both centres within 1.5 modules of a pair
    /// already tried), and not at all when a symbol already read covers either finder.
    /// </summary>
    private static void RunPairInference(GreyImage full, List<PairPass> passes, ReadOptions options, ReadLimits limits, Budget budget, List<Found> found, ReadStats? stats, CancellationToken cancellationToken)
    {
        List<(FinderCandidate A, FinderCandidate B)> done = [];
        int placements = 0;
        foreach (PairPass pass in passes)
        {
            for (int i = 0; i < pass.Free.Count; i++)
            {
                for (int j = i + 1; j < pass.Free.Count; j++)
                {
                    if (budget.Exhausted || found.Count >= limits.MaxResults)
                    {
                        return;
                    }

                    FinderCandidate a = pass.Free[i];
                    FinderCandidate b = pass.Free[j];
                    double module = (a.ModuleSize + b.ModuleSize) / 2;
                    if (Math.Max(a.ModuleSize, b.ModuleSize) > PairModuleRatio * Math.Min(a.ModuleSize, b.ModuleSize)
                        || InsideAny(found, Centre(a)) || InsideAny(found, Centre(b))
                        || done.Exists(d => SamePair(d.A, d.B, a, b, module)))
                    {
                        continue;
                    }

                    done.Add((a, b));
                    foreach ((FinderCandidate tl, FinderCandidate first, FinderCandidate second) in Placements(a, b, module))
                    {
                        if (budget.Exhausted || placements++ >= MaxPairPlacements)
                        {
                            return;
                        }

                        cancellationToken.ThrowIfCancellationRequested();
                        if (stats is not null)
                        {
                            stats.PairInferences++;
                        }

                        // Ordered as the grouper orders a triple: top-right to bottom-left turns clockwise.
                        double cross = ((first.X - tl.X) * (second.Y - tl.Y)) - ((first.Y - tl.Y) * (second.X - tl.X));
                        List<FinderCandidate> three = cross > 0 ? [tl, first, second] : [tl, second, first];
                        Found? result = Attempt(full, pass.Threshold, pass.Inverted, three, new FinderTriple(0, 1, 2, 0), 1, options, out bool decoded, cancellationToken);
                        budget.Spend(decoded);
                        if (result is not null && !Overlaps(found, result))
                        {
                            found.Add(result);
                            break;
                        }
                    }
                }
            }
        }
    }

    // The placements of the third finder for a pair: as the top-left corner of a diagonal pair
    // (two), or with either finder as the top-left corner of a side pair (four). Only versions
    // 1–40, with 15 % slack, are allowed.
    private static IEnumerable<(FinderCandidate TopLeft, FinderCandidate First, FinderCandidate Second)> Placements(FinderCandidate a, FinderCandidate b, double module)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        double d = Math.Sqrt((dx * dx) + (dy * dy));
        (double X, double Y) perp = (-dy / d, dx / d);
        double diagonalSize = (d / (module * Math.Sqrt(2))) + 7;
        if (diagonalSize >= 21 / 1.15 && diagonalSize <= 177 * 1.15)
        {
            (double X, double Y) mid = ((a.X + b.X) / 2, (a.Y + b.Y) / 2);
            foreach (int sign in new[] { 1, -1 })
            {
                yield return (new FinderCandidate(mid.X + (sign * perp.X * d / 2), mid.Y + (sign * perp.Y * d / 2), module, 0), a, b);
            }
        }

        double sideSize = (d / module) + 7;
        if (sideSize >= 21 / 1.15 && sideSize <= 177 * 1.15)
        {
            foreach ((FinderCandidate corner, FinderCandidate other) in new[] { (a, b), (b, a) })
            {
                foreach (int sign in new[] { 1, -1 })
                {
                    yield return (corner, other, new FinderCandidate(corner.X + (sign * perp.X * d), corner.Y + (sign * perp.Y * d), module, 0));
                }
            }
        }
    }

    private static bool SamePair(FinderCandidate a, FinderCandidate b, FinderCandidate c, FinderCandidate e, double module)
    {
        double reach = 1.5 * module;
        return (Distance(Centre(a), Centre(c)) < reach && Distance(Centre(b), Centre(e)) < reach) || (Distance(Centre(a), Centre(e)) < reach && Distance(Centre(b), Centre(c)) < reach);
    }

    /// <summary>
    /// A finder estimate from a reduced copy, re-measured in the full image (0.2.0 T2-3): finder
    /// detection on a window of about <see cref="RefineWindowModules"/> estimated modules around
    /// it, and the nearest finder there (within 1.5 estimated modules, module size within 1.5×).
    /// Returns the estimate itself when nothing is found. Each estimate is measured once.
    /// </summary>
    private static FinderCandidate Refine(GreyImage full, bool inverted, FinderCandidate c, Dictionary<FinderCandidate, FinderCandidate?> cache, ReadLimits limits, CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(c, out FinderCandidate? cached))
        {
            return cached ?? c;
        }

        FinderCandidate? best = null;
        int reach = (int)Math.Ceiling(RefineWindowModules * c.ModuleSize);
        int x0 = Math.Max(0, (int)c.X - reach);
        int y0 = Math.Max(0, (int)c.Y - reach);
        int x1 = Math.Min(full.Width, (int)c.X + reach);
        int y1 = Math.Min(full.Height, (int)c.Y + reach);
        if (x1 - x0 >= 3 * BlockThreshold.BlockSize && y1 - y0 >= 3 * BlockThreshold.BlockSize)
        {
            GreyImage window = full.Tile(x0, y0, x1 - x0, y1 - y0);
            limits.RequireWorkingBytes(BlockThreshold.PlannedBytes(window.Width, window.Height));
            double bestDistance = double.MaxValue;
            foreach (FinderCandidate f in FinderDetector.Find(window, BlockThreshold.Compute(window, true), inverted, limits, cancellationToken))
            {
                double dx = f.X + x0 - c.X;
                double dy = f.Y + y0 - c.Y;
                double distance = Math.Sqrt((dx * dx) + (dy * dy));
                double ratio = f.ModuleSize / c.ModuleSize;
                if (distance < 1.5 * c.ModuleSize && ratio > 1 / 1.5 && ratio < 1.5 && distance < bestDistance)
                {
                    best = f with { X = f.X + x0, Y = f.Y + y0 };
                    bestDistance = distance;
                }
            }
        }

        cache[c] = best;
        return best ?? c;
    }

    /// <summary>
    /// A failed first attempt to retry at full resolution (D-045): its finder estimates (three for
    /// QR, one for Micro QR), its pass's threshold and polarity, and the triple's score. At most one
    /// per failed first attempt, so the list is bounded by L-4 and the rejection cap.
    /// </summary>
    private sealed record Retry(BlockThreshold Threshold, bool Inverted, FinderCandidate[] Finders, double Score);

    /// <summary>Overlapping tiles of at most <see cref="DetectionPixels"/> covering an image (T5-12): 2,000-pixel squares overlapping by 400, the last row and column moved in to end at the edge.</summary>
    private static IEnumerable<(int X, int Y, int Width, int Height)> Tiles(int width, int height)
    {
        const int Side = TileSide;
        const int Step = TileSide - TileOverlap;
        for (int y = 0; ; y += Step)
        {
            int ty = Math.Max(0, Math.Min(y, height - Side));
            for (int x = 0; ; x += Step)
            {
                int tx = Math.Max(0, Math.Min(x, width - Side));
                yield return (tx, ty, Math.Min(Side, width - tx), Math.Min(Side, height - ty));
                if (tx + Side >= width)
                {
                    break;
                }
            }

            if (ty + Side >= height)
            {
                break;
            }
        }
    }

    /// <summary>The attempt budget shared by every pass and tile of one image (L-4, T5-2).</summary>
    private sealed class Budget(int maxAttempts, int maxRejections)
    {
        private int _attempts;
        private int _rejections;

        public int Attempts => _attempts;

        public int Rejections => _rejections;

        public bool Exhausted => _attempts >= maxAttempts || _rejections >= maxRejections;

        public void Spend(bool decoded)
        {
            if (decoded)
            {
                _attempts++;
            }
            else
            {
                _rejections++;
            }
        }
    }

    /// <summary>Reads every symbol in a pixel buffer (converted to luminance first; see <see cref="LuminanceImage.FromPixels"/>).</summary>
    /// <param name="pixels">The pixels.</param>
    /// <param name="options">Options; defaults when null.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The symbols found; empty if none.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="pixels"/> is null.</exception>
    /// <exception cref="BarcodeLimitExceededException">The image passes a limit.</exception>
    /// <exception cref="OperationCanceledException">The token was cancelled.</exception>
    public static IReadOnlyList<BarcodeResult> Read(PixelBuffer pixels, ReadOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        options ??= new ReadOptions();
        LuminanceImage image = LuminanceImage.FromPixels(pixels, options.Limits ?? ReadLimits.Default, cancellationToken);
        return Read(image, options, cancellationToken);
    }

    /// <summary>
    /// One attempt (Rule 5 B-49): one finder triple. For each version tried (the estimate, a
    /// version read from the version blocks, then ±1; B-45) up to four sampled grids: the two
    /// best maps (alignment-anchored, then edge-based perspective or affine) × the two sampling
    /// decisions.
    /// </summary>
    private static Found? Attempt(GreyImage image, BlockThreshold threshold, bool inverted, List<FinderCandidate> candidates, FinderTriple triple, int scale, ReadOptions options, out bool decoded, CancellationToken cancellationToken)
    {
        decoded = false;
        FinderCandidate tl = candidates[triple.TopLeft];
        FinderCandidate tr = candidates[triple.TopRight];
        FinderCandidate bl = candidates[triple.BottomLeft];
        (double X, double Y) pTl = (tl.X * scale, tl.Y * scale);
        (double X, double Y) pTr = (tr.X * scale, tr.Y * scale);
        (double X, double Y) pBl = (bl.X * scale, bl.Y * scale);
        double module = (tl.ModuleSize + tr.ModuleSize + bl.ModuleSize) / 3 * scale;
        double span = (Distance(pTl, pTr) + Distance(pTl, pBl)) / 2;
        int estimate = Math.Clamp((int)Math.Round(((span / module) + 7 - 17) / 4), 1, 40);

        // Versions tried, at most 5 here (B-45, TRACE §15): first the sizes counted on the two
        // timing patterns, then the estimate from the finder spacing and its neighbours (±2 from
        // version 7 up, where the module-size estimate drifts more). The version information can
        // add one more below. The timing check makes wrong guesses cheap.
        List<int> versions = [];
        // D-054: the two timing patterns are walked between lines measured at each finder's own
        // outer ring, each end with its own module size, so they still count under perspective.
        (double X, double Y) downUnit = Scale(Subtract(pBl, pTl), 1 / Math.Max(Distance(pTl, pBl), 1e-9));
        (double X, double Y) acrossUnit = Scale(Subtract(pTr, pTl), 1 / Math.Max(Distance(pTl, pTr), 1e-9));
        double mTl = tl.ModuleSize * scale;
        double mTr = tr.ModuleSize * scale;
        double mBl = bl.ModuleSize * scale;
        (double X, double Y) Ring((double X, double Y) centre, (double X, double Y) unit, double m) => QrSampler.OuterRingCentre(image, threshold, inverted, centre, unit, m) ?? Add(centre, Scale(unit, 3 * m));
        TimingWalk? rowWalk = QrSampler.WalkTiming(image, threshold, inverted, Ring(pTl, downUnit, mTl), Ring(pTr, downUnit, mTr), mTl, mTr);
        TimingWalk? columnWalk = QrSampler.WalkTiming(image, threshold, inverted, Ring(pTl, acrossUnit, mTl), Ring(pBl, acrossUnit, mBl), mTl, mBl);
        foreach (TimingWalk? walk in new[] { rowWalk, columnWalk })
        {
            if (walk is not null && !versions.Contains((walk.Size - 17) / 4))
            {
                versions.Add((walk.Size - 17) / 4);
            }
        }

        foreach (int v in estimate >= 7 ? new[] { estimate, estimate + 1, estimate - 1, estimate + 2, estimate - 2 } : new[] { estimate, estimate + 1, estimate - 1 })
        {
            if (v >= 1 && v <= 40 && !versions.Contains(v) && versions.Count < 5)
            {
                versions.Add(v);
            }
        }

        bool versionAdded = false;
        for (int vi = 0; vi < versions.Count; vi++)
        {
            int version = versions[vi];
            int n = (4 * version) + 17;
            // A cheap gate first: the timing patterns through the perspective basis, before the
            // alignment search that Maps does (T5: rejected triples must stay cheap).
            Homography? tracked = Tracked(rowWalk, columnWalk, pTl, pTr, pBl, n);
            // D-059: the finder-edge corner can be pulled off by a hard shadow or glare along an
            // edge, so the cheap gate also accepts the affine map when it fits.
            if (Basis(image, threshold, inverted, pTl, pTr, pBl, n, tracked) is not (Homography cheapAffine, Homography cheap)
                || (QrSampler.TimingMatch(image, cheap, n, inverted) < TimingGate && QrSampler.TimingMatch(image, cheapAffine, n, inverted) < TimingGate))
            {
                // D-067: under strong perspective only one timing walk may count, and the edge
                // corner misses. When that walk has counted this size, the other axis's
                // perspective is searched for; the map found replaces the tracked one only if it
                // fits both timing patterns.
                Homography? oneWalk = tracked is null ? OneWalk(image, inverted, rowWalk, columnWalk, pTl, pTr, pBl, n) : null;
                if (oneWalk is null || QrSampler.TimingMatch(image, oneWalk, n, inverted) < TimingAgreement)
                {
                    continue;
                }

                tracked = oneWalk;
            }

            List<(IModuleMap Map, Homography Outline)> maps = Maps(image, threshold, inverted, pTl, pTr, pBl, version, tracked, rowWalk, columnWalk);
            if (maps.Count == 0)
            {
                continue;
            }

            // D-059: when the first map misses the timing patterns but the other one fits them, the
            // fitting one goes first instead of the version being skipped. A version whose first
            // map fits is sampled exactly as before.
            if (QrSampler.TimingMatch(image, maps[0].Map, n, inverted) < TimingAgreement)
            {
                int fitting = maps.FindIndex(m => QrSampler.TimingMatch(image, m.Map, n, inverted) >= TimingAgreement);
                if (fitting < 0)
                {
                    continue;
                }

                (maps[0], maps[fitting]) = (maps[fitting], maps[0]);
            }

            foreach ((IModuleMap map, Homography outline, SampleDecision decision) in Grids(image, threshold, inverted, maps, version, n))
            {
                cancellationToken.ThrowIfCancellationRequested();
                ModuleSamples samples = QrSampler.Sample(image, threshold, inverted, map, n, decision);
                decoded = true;
                if (version >= 7)
                {
                    int read = QrSymbolDecoder.ReadVersion(samples);
                    // At most one version per attempt comes from the version information,
                    // so an attempt tries at most 6 versions (worst case: 05 design note).
                    if (!versionAdded && read != 0 && read != version && !versions.Contains(read))
                    {
                        versions.Insert(vi + 1, read);
                        versionAdded = true;
                    }
                }

                SymbolContent? content = QrSymbolDecoder.Decode(samples, options.DefaultTextEncoding, cancellationToken);
                bool mirrored = false;
                if (content is null && options.MirroredInEffect)
                {
                    content = QrSymbolDecoder.Decode(samples.Transposed(), options.DefaultTextEncoding, cancellationToken);
                    mirrored = content is not null;
                }

                if (content is not null)
                {
                    ImagePoint[] corners = [Point(outline.Map(0, 0)), Point(outline.Map(n, 0)), Point(outline.Map(n, n)), Point(outline.Map(0, n))];
                    return new Found(new BarcodeResult(content, BarcodeFormat.QrCode, corners, mirrored, inverted), corners);
                }
            }
        }

        return null;
    }

    /// <summary>
    /// The affine map from the three finder centres, and the perspective basis: the same with a
    /// fourth point where the finders' outer edge lines meet (<see cref="FinderEdges"/>), or the
    /// affine map when the edges disagree with it. No alignment search, so it is cheap.
    /// </summary>
    private static (Homography Affine, Homography Basis)? Basis(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) pTl, (double X, double Y) pTr, (double X, double Y) pBl, int n, Homography? tracked)
    {
        Homography? affine = Homography.Affine((3.5, 3.5), (n - 3.5, 3.5), (3.5, n - 3.5), pTl, pTr, pBl);
        if (affine is null)
        {
            return null;
        }

        // Edge-based fourth point (n − 3.5, n − 3.5).
        Homography basis = affine;
        (double X, double Y) u = Subtract(affine.Map(4.5, 3.5), affine.Map(3.5, 3.5));
        (double X, double Y) v = Subtract(affine.Map(3.5, 4.5), affine.Map(3.5, 3.5));
        (double X, double Y)? right = FinderEdges.EdgeDirection(image, threshold, inverted, pTr, u, v);
        (double X, double Y)? bottom = FinderEdges.EdgeDirection(image, threshold, inverted, pBl, v, u);
        if (right is (double, double) dr && bottom is (double, double) db && FinderEdges.Intersect(pTr, dr, pBl, db) is (double, double) corner)
        {
            (double X, double Y) guess = affine.Map(n - 3.5, n - 3.5);
            if (Distance(corner, guess) < 0.25 * Distance(pTl, guess))
            {
                basis = Homography.FromPoints([(3.5, 3.5), (n - 3.5, 3.5), (3.5, n - 3.5), (n - 3.5, n - 3.5)], [pTl, pTr, pBl, corner]) ?? affine;
            }
        }

        // D-054: the timing-tracked map instead, when it fits the timing patterns better.
        if (tracked is not null && QrSampler.TimingMatch(image, tracked, n, inverted) > QrSampler.TimingMatch(image, basis, n, inverted))
        {
            basis = tracked;
        }

        return (affine, basis);
    }

    /// <summary>
    /// The timing-tracked map (0.2.0 T2, D-054): the least-squares homography through the three
    /// finder centres and the measured centres of the timing modules on row 6 and column 6. Both
    /// walks must count this size. Points on two lines fix the perspective along each of them,
    /// which the three finder centres alone can't, so this holds under strong perspective where
    /// the affine map and the finder-edge corner drift off the timing patterns. Null otherwise.
    /// </summary>
    /// <summary>
    /// D-067: the map from the three finder centres and the one timing walk that counted
    /// <paramref name="n"/>, with the other axis's perspective found by search. The search moves
    /// the point half-way along the finder-to-finder line of the other axis (module 3.5,
    /// n / 2) from 30 % to 70 % of that line in 1 % steps, fits each map by least squares to the
    /// finders and the walk's module centres, and keeps the one that fits the timing patterns
    /// best. Null unless exactly one walk counted <paramref name="n"/>.
    /// </summary>
    private static Homography? OneWalk(GreyImage image, bool inverted, TimingWalk? row, TimingWalk? column, (double X, double Y) pTl, (double X, double Y) pTr, (double X, double Y) pBl, int n)
    {
        bool rowCounted = row is not null && row.Size == n;
        bool columnCounted = column is not null && column.Size == n;
        if (rowCounted == columnCounted)
        {
            return null;
        }

        TimingWalk walk = rowCounted ? row! : column!;
        (double X, double Y) far = rowCounted ? pBl : pTr;
        List<(double U, double V)> from = [(3.5, 3.5), (n - 3.5, 3.5), (3.5, n - 3.5)];
        List<(double X, double Y)> to = [pTl, pTr, pBl];
        for (int k = 0; k < walk.Centres.Length; k++)
        {
            from.Add(rowCounted ? (k + 7.5, 6.5) : (6.5, k + 7.5));
            to.Add(walk.Centres[k]);
        }

        from.Add(rowCounted ? (3.5, n / 2.0) : (n / 2.0, 3.5));
        to.Add(pTl);
        Homography? best = null;
        double bestMatch = -1;
        for (int step = 0; step <= OneWalkSteps; step++)
        {
            double share = OneWalkFirst + (step * (OneWalkLast - OneWalkFirst) / OneWalkSteps);
            to[^1] = Add(pTl, Scale(Subtract(far, pTl), share));
            Homography? h = Homography.FitLeastSquares([.. from], [.. to]);
            if (h is null)
            {
                continue;
            }

            double match = QrSampler.TimingMatch(image, h, n, inverted);
            if (match > bestMatch)
            {
                bestMatch = match;
                best = h;
            }
        }

        return best;
    }

    private static Homography? Tracked(TimingWalk? row, TimingWalk? column, (double X, double Y) pTl, (double X, double Y) pTr, (double X, double Y) pBl, int n)
    {
        if (row is null || column is null || row.Size != n || column.Size != n)
        {
            return null;
        }

        List<(double U, double V)> from = [(3.5, 3.5), (n - 3.5, 3.5), (3.5, n - 3.5)];
        List<(double X, double Y)> to = [pTl, pTr, pBl];
        for (int k = 0; k < row.Centres.Length; k++)
        {
            from.Add((k + 7.5, 6.5));
            to.Add(row.Centres[k]);
        }

        for (int k = 0; k < column.Centres.Length; k++)
        {
            from.Add((6.5, k + 7.5));
            to.Add(column.Centres[k]);
        }

        return Homography.FitLeastSquares([.. from], [.. to]);
    }

    /// <summary>
    /// The sampled grids for one version, at most four (B-49): each map with both decisions. Up to
    /// v6 (no alignment lattice), the last grid is the best map with local shifts measured from
    /// the image (<see cref="ShiftedModuleMap"/>, T5-20, creased or crumpled paper), sampled by
    /// neighbourhood, in place of the second map's threshold grid. Then, only when the quiet zone
    /// shows a straight shadow edge (D-068), each map sampled with that edge split off
    /// (<see cref="SampleDecision.ShadowSplit"/>), and up to v6 the best map again moved by a
    /// fifth of a module in each of 8 directions (D-069).
    /// </summary>
    private static IEnumerable<(IModuleMap Map, Homography Outline, SampleDecision Decision)> Grids(GreyImage image, BlockThreshold threshold, bool inverted, List<(IModuleMap Map, Homography Outline)> maps, int version, int n)
    {
        for (int m = 0; m < maps.Count; m++)
        {
            if (!(m == 1 && version <= 6))
            {
                yield return (maps[m].Map, maps[m].Outline, SampleDecision.Threshold);
            }

            yield return (maps[m].Map, maps[m].Outline, SampleDecision.Neighbourhood);
        }

        if (version <= 6 && maps.Count > 0)
        {
            yield return (new ShiftedModuleMap(image, threshold, maps[0].Map, n), maps[0].Outline, SampleDecision.Neighbourhood);
        }

        // D-068: last, each map once more with a straight shadow edge split off, when the quiet
        // zone shows one.
        for (int m = 0; m < maps.Count; m++)
        {
            if (QrSampler.ShadowSides(image, inverted, maps[m].Map, n) is not null)
            {
                yield return (maps[m].Map, maps[m].Outline, SampleDecision.ShadowSplit);
            }
        }

        // D-069: up to v6, where the map rests on the three finder centres and one alignment
        // pattern, a module next to the shadow edge can flip on a fraction of a pixel; the best
        // map is tried again moved by a fifth of a module each way.
        if (version <= 6 && maps.Count > 0 && QrSampler.ShadowSides(image, inverted, maps[0].Map, n) is not null)
        {
            foreach ((double du, double dv) in ShadowOffsets)
            {
                yield return (new OffsetModuleMap(maps[0].Map, du, dv), maps[0].Outline, SampleDecision.ShadowSplit);
            }
        }
    }

    /// <summary>The moves, in modules, for the shadow-split retries of small symbols (D-069).</summary>
    private static readonly (double U, double V)[] ShadowOffsets = [(0.2, 0), (-0.2, 0), (0, 0.2), (0, -0.2), (0.2, 0.2), (-0.2, -0.2), (0.2, -0.2), (-0.2, 0.2)];

    /// <summary>
    /// The two best module-to-image maps for a version, in this order of preference: the
    /// alignment-anchored homography (v ≥ 2, when the bottom-right alignment pattern is found),
    /// the edge-based perspective map (fourth point from the finder edges,
    /// <see cref="FinderEdges"/>), and the affine map from the three finder centres.
    /// </summary>
    private static List<(IModuleMap Map, Homography Outline)> Maps(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) pTl, (double X, double Y) pTr, (double X, double Y) pBl, int version, Homography? tracked, TimingWalk? rowWalk, TimingWalk? columnWalk)
    {
        int n = (4 * version) + 17;
        List<(IModuleMap, Homography)> maps = [];
        if (Basis(image, threshold, inverted, pTl, pTr, pBl, n, tracked) is not (Homography affine, Homography basis))
        {
            return maps;
        }

        if (version >= 2)
        {
            (double X, double Y) predicted = basis.Map(n - 6.5, n - 6.5);
            (double X, double Y) au = Subtract(basis.Map(n - 5.5, n - 6.5), predicted);
            (double X, double Y) av = Subtract(basis.Map(n - 6.5, n - 5.5), predicted);
            if (QrSampler.FindAlignment(image, threshold, inverted, predicted, au, av) is (double, double) a)
            {
                Homography? anchored = Homography.FromPoints([(3.5, 3.5), (n - 3.5, 3.5), (3.5, n - 3.5), (n - 6.5, n - 6.5)], [pTl, pTr, pBl, a]);
                if (anchored is not null)
                {
                    if (version >= 7)
                    {
                        LatticeCorrectedMap? corrected = LatticeCorrectedMap.Measure(
                            anchored,
                            Chuvadi.Barcodes.QrFamily.QrVersionFacts.GetAlignmentCentres(version),
                            (p, au2, av2) => QrSampler.FindAlignment(image, threshold, inverted, p, au2, av2, 2));
                        if (corrected is not null)
                        {
                            maps.Add((corrected, anchored));
                        }
                    }

                    // D-058: when both timing patterns were walked for this size and the anchored map
                    // misses them, the anchored map corrected along them comes first: on a page that
                    // isn't flat it fits both the timing patterns and the alignment pattern, where
                    // neither homography alone does. Where the anchored map already fits the timing
                    // patterns as well, nothing changes.
                    if (version <= 6 && tracked is not null && rowWalk is not null && columnWalk is not null
                        && TimingCorrectedMap.Create(anchored, n, n - 7, rowWalk.Centres, columnWalk.Centres) is TimingCorrectedMap timingCorrected
                        && QrSampler.TimingMatch(image, timingCorrected, n, inverted) > QrSampler.TimingMatch(image, anchored, n, inverted) + CorrectionMargin)
                    {
                        maps.Insert(0, (timingCorrected, anchored));
                    }

                    maps.Add((anchored, anchored));
                }
            }
        }

        maps.Add((basis, basis));
        if (!ReferenceEquals(basis, affine))
        {
            maps.Add((affine, affine));
        }

        // At most two maps, so at most four sampled grids per version (B-49).
        return maps.Count > 2 ? maps.GetRange(0, 2) : maps;
    }

    /// <summary>
    /// Rule 5 B-50 order: top to bottom, then left to right, by each symbol's first corner.
    /// Symbols whose first corners differ in height by less than half the shorter symbol's
    /// height count as one row, so a row of codes reads left to right even when they're not
    /// exactly level.
    /// </summary>
    private static List<Found> ReadingOrder(List<Found> found)
    {
        found.Sort((a, b) => a.Result.Corners[0].Y != b.Result.Corners[0].Y ? a.Result.Corners[0].Y.CompareTo(b.Result.Corners[0].Y) : a.Result.Corners[0].X.CompareTo(b.Result.Corners[0].X));
        List<Found> ordered = [];
        int start = 0;
        while (start < found.Count)
        {
            int end = start + 1;
            double rowTop = found[start].Result.Corners[0].Y;
            double height = Height(found[start]);
            while (end < found.Count && found[end].Result.Corners[0].Y - rowTop < 0.5 * Math.Min(height, Height(found[end])))
            {
                end++;
            }

            List<Found> row = found.GetRange(start, end - start);
            row.Sort((a, b) => a.Result.Corners[0].X != b.Result.Corners[0].X ? a.Result.Corners[0].X.CompareTo(b.Result.Corners[0].X) : a.Result.Corners[0].Y.CompareTo(b.Result.Corners[0].Y));
            ordered.AddRange(row);
            start = end;
        }

        return ordered;
    }

    private static double Height(Found f)
    {
        double top = Math.Min(Math.Min(f.Quad[0].Y, f.Quad[1].Y), Math.Min(f.Quad[2].Y, f.Quad[3].Y));
        double bottom = Math.Max(Math.Max(f.Quad[0].Y, f.Quad[1].Y), Math.Max(f.Quad[2].Y, f.Quad[3].Y));
        return bottom - top;
    }

    /// <summary>
    /// One Micro QR attempt: the best placements around one finder (<see cref="MicroQrLocator"/>).
    /// Each is sampled through its affine map, then, if that fails, through keystone variants
    /// for perspective: the far corner (n − 0.5, n − 0.5) moved by up to ±1.5 modules along each
    /// axis in half-module steps, nearest first, with the finder centre and the two timing ends
    /// fixed. Both sampling decisions each time.
    /// </summary>
    private static Found? AttemptMicro(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) centre, double module, ReadOptions options, bool secondLook, out bool decoded, CancellationToken cancellationToken)
    {
        decoded = false;
        foreach (MicroQrLocator.Placement placement in MicroQrLocator.Locate(image, threshold, inverted, centre, module, options.MirroredInEffect, secondLook))
        {
            int n = placement.Size;

            // Rule 5 F-4: a map is decoded only if its own timing patterns pass the same gate as the
            // placement, and at most MicroMapsDecoded of them: the timing-tracked map first (B-48 (2)),
            // then the placement's map, then its keystone variants nearest first.
            int decodedMaps = 0;
            foreach (Homography map in Candidates(image, threshold, inverted, placement, n))
            {
                if (decodedMaps >= (n == MicroQrStructure.SizeOf(1) ? M1MapsDecoded : MicroMapsDecoded))
                {
                    break;
                }

                if (MicroQrLocator.TimingScore(image, threshold, inverted, map, n) < MicroQrLocator.TimingGate)
                {
                    continue;
                }

                decodedMaps++;

                foreach (SampleDecision decision in new[] { SampleDecision.Threshold, SampleDecision.Neighbourhood })
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    ModuleSamples samples = QrSampler.Sample(image, threshold, inverted, map, n, decision);
                    decoded = true;
                    SymbolContent? content = MicroQrSymbolDecoder.Decode(samples, options.DefaultTextEncoding, cancellationToken);
                    if (content is null)
                    {
                        continue;
                    }

                    ImagePoint[] corners = [Point(map.Map(0, 0)), Point(map.Map(n, 0)), Point(map.Map(n, n)), Point(map.Map(0, n))];
                    if (placement.Mirrored)
                    {
                        // Keep the corners clockwise on screen, starting at the finder corner (B-57).
                        corners = [corners[0], corners[3], corners[2], corners[1]];
                    }

                    return new Found(new BarcodeResult(content, BarcodeFormat.MicroQrCode, corners, placement.Mirrored, inverted), corners);
                }
            }
        }

        return null;
    }

    /// <summary>
    /// The maps tried for a Micro QR placement: the timing-tracked map first, when tracking works
    /// (B-48 (2), TRACE §15), then the placement's own map and its keystone variants, nearest first.
    /// A placement whose map already came from tracking isn't tracked again.
    /// </summary>
    private static IEnumerable<Homography> Candidates(GreyImage image, BlockThreshold threshold, bool inverted, MicroQrLocator.Placement placement, int n)
    {
        if (!placement.Tracked && MicroQrLocator.TrackTiming(image, threshold, inverted, placement.Map, n) is Homography tracked)
        {
            yield return tracked;
        }

        foreach (Homography map in Keystones(placement.Map, n))
        {
            yield return map;
        }
    }

    private static IEnumerable<Homography> Keystones(Homography affine, int n)
    {
        yield return affine;
        (double X, double Y) p0 = affine.Map(3.5, 3.5);
        (double X, double Y) p1 = affine.Map(n - 0.5, 3.5);
        (double X, double Y) p2 = affine.Map(3.5, n - 0.5);
        (double X, double Y) p3 = affine.Map(n - 0.5, n - 0.5);
        (double X, double Y) u = Subtract(affine.Map(4.5, 3.5), p0);
        (double X, double Y) v = Subtract(affine.Map(3.5, 4.5), p0);
        List<(int, int)> steps = [];
        for (int du = -3; du <= 3; du++)
        {
            for (int dv = -3; dv <= 3; dv++)
            {
                if (du != 0 || dv != 0)
                {
                    steps.Add((du, dv));
                }
            }
        }

        steps.Sort((a, b) => ((a.Item1 * a.Item1) + (a.Item2 * a.Item2)).CompareTo((b.Item1 * b.Item1) + (b.Item2 * b.Item2)));
        foreach ((int du, int dv) in steps)
        {
            (double X, double Y) corner = (p3.X + (0.5 * ((du * u.X) + (dv * v.X))), p3.Y + (0.5 * ((du * u.Y) + (dv * v.Y))));
            Homography? map = Homography.FromPoints([(3.5, 3.5), (n - 0.5, 3.5), (3.5, n - 0.5), (n - 0.5, n - 0.5)], [p0, p1, p2, corner]);
            if (map is not null)
            {
                yield return map;
            }
        }
    }

    private static bool InsideAny(List<Found> found, (double X, double Y) point)
    {
        foreach (Found f in found)
        {
            if (Inside(f.Quad, point.X, point.Y))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Overlaps(List<Found> found, Found candidate)
    {
        double cx = 0;
        double cy = 0;
        foreach (ImagePoint p in candidate.Quad)
        {
            cx += p.X / 4;
            cy += p.Y / 4;
        }

        foreach (Found f in found)
        {
            if (Inside(f.Quad, cx, cy))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Inside(ImagePoint[] quad, double x, double y)
    {
        bool positive = false;
        bool negative = false;
        for (int i = 0; i < 4; i++)
        {
            ImagePoint a = quad[i];
            ImagePoint b = quad[(i + 1) % 4];
            double cross = ((b.X - a.X) * (y - a.Y)) - ((b.Y - a.Y) * (x - a.X));
            positive |= cross > 0;
            negative |= cross < 0;
        }

        return !(positive && negative);
    }

    private static ImagePoint Point((double X, double Y) p) => new(p.X, p.Y);

    private static (double X, double Y) Add((double X, double Y) a, (double X, double Y) b) => (a.X + b.X, a.Y + b.Y);

    private static (double X, double Y) Subtract((double X, double Y) a, (double X, double Y) b) => (a.X - b.X, a.Y - b.Y);

    private static (double X, double Y) Scale((double X, double Y) a, double factor) => (a.X * factor, a.Y * factor);

    private static double Distance((double X, double Y) a, (double X, double Y) b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));

    private sealed record Found(BarcodeResult Result, ImagePoint[] Quad);
}
