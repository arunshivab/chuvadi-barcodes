namespace Chuvadi.Barcodes.Decoders;

/// <summary>How much work the reader puts into one image (Rule 5 B-82).</summary>
public enum ReadEffort
{
    /// <summary>One binarisation pass, detection on the downscaled copy only, no inverted or mirrored pass, no camera methods.</summary>
    Fast = 0,

    /// <summary>
    /// The default: every standard method, within the limits. When the first local binarisation
    /// pass finds no symbol, it looks again on finer blocks (better under blur and uneven light)
    /// before the global pass.
    /// </summary>
    Normal = 1,

    /// <summary>
    /// Normal, plus the finer-block pass on every image, not only when the first pass found nothing
    /// (better under hard shadows, blur and tilt), plus, for images larger than the 4 MP detection size, detection again at full
    /// resolution in overlapping tiles, so small codes in large photos are found. It shares Normal's
    /// attempt limit (<see cref="ReadLimits.MaxSymbolAttempts"/>), so its worst case is the same; it
    /// typically takes 2 times (small images) to 10 times (12 MP photos) as long as Normal.
    /// </summary>
    Thorough = 2,
}
