using Chuvadi.Barcodes.QrFamily;

namespace Chuvadi.Barcodes.Encoders.QrFamily;

/// <summary>Per-version facts for Micro QR Code (M1–M4).</summary>
/// <remarks>
/// Free descriptions give only part of this (see docs/design/cleanroom/TRACE.md, U-11 to
/// U-14). Sources per item: data bits per version/level from LEADTOOLS' Micro QR page
/// (20, 40, 32, 84, 68, 128, 112, 80); modes per version from Accusoft's Micro QR page.
/// Inferred from Zint 2.13.0 output (black box, exhaustive where marked): check codeword
/// counts (all 8 version/levels, by Reed–Solomon consistency of the placed codewords);
/// the 4-bit final data codeword of M1 and M3 (high nibble of the last data byte for the
/// check computation); mode-indicator widths 0/1/2/3 bits; character-count widths;
/// terminator 2V+1 bits; symbol numbers 0–7 used in the format information.
/// </remarks>
internal static class MicroQrFacts
{
    /// <summary>Gets the symbol size (2V + 9).</summary>
    public static int SizeOf(int version) => MicroQrStructure.SizeOf(version);

    /// <summary>Data capacity in bits, or -1 when the level doesn't exist for the version.</summary>
    public static int DataBits(int version, MicroQrErrorCorrectionLevel level) => MicroQrStructure.DataBits(version, level);

    /// <summary>Check codewords (inferred from Zint output: RS-consistent for every version/level).</summary>
    public static int CheckCodewords(int version, MicroQrErrorCorrectionLevel level) => MicroQrStructure.CheckCodewords(version, level);

    /// <summary>Gets the 3-bit symbol number of a version and level.</summary>
    public static int SymbolNumber(int version, MicroQrErrorCorrectionLevel level) => MicroQrStructure.SymbolNumber(version, level);

    public static int ModeIndicatorBits(int version) => version - 1;

    /// <summary>Mode-indicator value: numeric 0, alphanumeric 1, byte 2, Kanji 3.</summary>
    public static int ModeIndicatorValue(QrSegmentMode mode) => mode switch
    {
        QrSegmentMode.Numeric => 0,
        QrSegmentMode.Alphanumeric => 1,
        QrSegmentMode.Byte => 2,
        _ => 3,
    };

    /// <summary>Character-count width, or -1 when the version doesn't offer the mode.</summary>
    public static int CountBits(QrSegmentMode mode, int version) => mode switch
    {
        QrSegmentMode.Numeric => version + 2,
        QrSegmentMode.Alphanumeric => version >= 2 ? version + 1 : -1,
        QrSegmentMode.Byte => version >= 3 ? version + 1 : -1,
        QrSegmentMode.Kanji => version >= 3 ? version : -1,
        _ => -1,
    };

    public static int TerminatorBits(int version) => (2 * version) + 1;

    public static SegmentCosts Costs(int version)
    {
        int indicator = ModeIndicatorBits(version);
        return new SegmentCosts(
            Header(QrSegmentMode.Numeric, version, indicator),
            Header(QrSegmentMode.Alphanumeric, version, indicator),
            Header(QrSegmentMode.Byte, version, indicator),
            Header(QrSegmentMode.Kanji, version, indicator));
    }

    private static int Header(QrSegmentMode mode, int version, int indicator)
    {
        int count = CountBits(mode, version);
        return count < 0 ? -1 : indicator + count;
    }
}
