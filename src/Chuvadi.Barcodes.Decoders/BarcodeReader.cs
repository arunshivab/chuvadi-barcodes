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
    public static IReadOnlyList<BarcodeResult> Read(LuminanceImage image, ReadOptions? options = null, CancellationToken cancellationToken = default)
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

                Search(full, detect, 0, 0, inverted, local, block, qr, micro, options, limits, budget, found, cancellationToken);
            }

            // Thorough (B-82, T5-12): when detection ran on a reduced copy, read the full-resolution
            // image again in overlapping tiles, so codes too small for the reduced copy are found.
            // Every tile spends the same attempt budget, so the worst case per image is unchanged.
            if (options.Effort == ReadEffort.Thorough && detect.Scale > 1)
            {
                foreach ((int x, int y, int w, int h) in Tiles(full.Width, full.Height))
                {
                    GreyImage tile = full.Tile(x, y, w, h);
                    Search(full, tile, x, y, inverted, true, BlockThreshold.BlockSize, qr, micro, options, limits, budget, found, cancellationToken);
                }
            }
        }

        found = ReadingOrder(found);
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
    private static void Search(GreyImage full, GreyImage detect, int originX, int originY, bool inverted, bool local, int block, bool qr, bool micro, ReadOptions options, ReadLimits limits, Budget budget, List<Found> found, CancellationToken cancellationToken)
    {
        limits.RequireWorkingBytes(BlockThreshold.PlannedBytes(detect.Width, detect.Height, block));
        BlockThreshold detectThreshold = BlockThreshold.Compute(detect, local, block);
        BlockThreshold fullThreshold = detectThreshold.Scaled(detect.Scale).At(originX, originY);
        cancellationToken.ThrowIfCancellationRequested();
        List<FinderCandidate> detected = FinderDetector.Find(detect, detectThreshold, inverted, limits, cancellationToken);
        List<FinderTriple> triples = qr ? FinderGrouper.Group(detected, limits, cancellationToken) : [];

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

            if (result is null || Overlaps(found, result))
            {
                continue;
            }

            found.Add(result);
            used.Add(triple.TopLeft);
            used.Add(triple.TopRight);
            used.Add(triple.BottomLeft);
        }

        // Micro QR (B-52): every finder not used by a QR result and not inside one.
        for (int i = 0; micro && i < candidates.Count && i < limits.MaxFinderCandidates; i++)
        {
            if (budget.Exhausted || found.Count >= limits.MaxResults)
            {
                break;
            }

            FinderCandidate c = candidates[i];
            (double X, double Y) centre = (c.X, c.Y);
            if (used.Contains(i) || InsideAny(found, centre))
            {
                continue;
            }

            cancellationToken.ThrowIfCancellationRequested();
            Found? result = AttemptMicro(full, fullThreshold, inverted, centre, c.ModuleSize, options, out bool decoded, cancellationToken);
            budget.Spend(decoded);

            if (result is not null && !Overlaps(found, result))
            {
                found.Add(result);
                used.Add(i);
            }
        }
    }

    private static (double X, double Y) Centre(FinderCandidate c) => (c.X, c.Y);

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
        (double X, double Y) down = Scale(Subtract(pBl, pTl), 3 * module / Math.Max(Distance(pTl, pBl), 1e-9));
        (double X, double Y) across = Scale(Subtract(pTr, pTl), 3 * module / Math.Max(Distance(pTl, pTr), 1e-9));
        foreach (int? size in new[] { QrSampler.TimingSize(image, threshold, inverted, pTl, pTr, down, module), QrSampler.TimingSize(image, threshold, inverted, pTl, pBl, across, module) })
        {
            if (size is int counted && !versions.Contains((counted - 17) / 4))
            {
                versions.Add((counted - 17) / 4);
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
            if (Basis(image, threshold, inverted, pTl, pTr, pBl, n) is not (_, Homography cheap) || QrSampler.TimingMatch(image, cheap, n, inverted) < TimingGate)
            {
                continue;
            }

            List<(IModuleMap Map, Homography Outline)> maps = Maps(image, threshold, inverted, pTl, pTr, pBl, version);
            if (maps.Count == 0 || QrSampler.TimingMatch(image, maps[0].Map, n, inverted) < TimingAgreement)
            {
                continue;
            }

            foreach ((IModuleMap map, Homography outline, SampleDecision decision) in Grids(image, threshold, maps, version, n))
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
    private static (Homography Affine, Homography Basis)? Basis(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) pTl, (double X, double Y) pTr, (double X, double Y) pBl, int n)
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

        return (affine, basis);
    }

    /// <summary>
    /// The sampled grids for one version, at most four (B-49): each map with both decisions. Up to
    /// v6 (no alignment lattice), the last grid is the best map with local shifts measured from
    /// the image (<see cref="ShiftedModuleMap"/>, T5-20, creased or crumpled paper), sampled by
    /// neighbourhood, in place of the second map's threshold grid.
    /// </summary>
    private static IEnumerable<(IModuleMap Map, Homography Outline, SampleDecision Decision)> Grids(GreyImage image, BlockThreshold threshold, List<(IModuleMap Map, Homography Outline)> maps, int version, int n)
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
    }

    /// <summary>
    /// The two best module-to-image maps for a version, in this order of preference: the
    /// alignment-anchored homography (v ≥ 2, when the bottom-right alignment pattern is found),
    /// the edge-based perspective map (fourth point from the finder edges,
    /// <see cref="FinderEdges"/>), and the affine map from the three finder centres.
    /// </summary>
    private static List<(IModuleMap Map, Homography Outline)> Maps(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) pTl, (double X, double Y) pTr, (double X, double Y) pBl, int version)
    {
        int n = (4 * version) + 17;
        List<(IModuleMap, Homography)> maps = [];
        if (Basis(image, threshold, inverted, pTl, pTr, pBl, n) is not (Homography affine, Homography basis))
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
    private static Found? AttemptMicro(GreyImage image, BlockThreshold threshold, bool inverted, (double X, double Y) centre, double module, ReadOptions options, out bool decoded, CancellationToken cancellationToken)
    {
        decoded = false;
        foreach (MicroQrLocator.Placement placement in MicroQrLocator.Locate(image, threshold, inverted, centre, module, options.MirroredInEffect))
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

    private static (double X, double Y) Subtract((double X, double Y) a, (double X, double Y) b) => (a.X - b.X, a.Y - b.Y);

    private static (double X, double Y) Scale((double X, double Y) a, double factor) => (a.X * factor, a.Y * factor);

    private static double Distance((double X, double Y) a, (double X, double Y) b) => Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y)));

    private sealed record Found(BarcodeResult Result, ImagePoint[] Quad);
}
