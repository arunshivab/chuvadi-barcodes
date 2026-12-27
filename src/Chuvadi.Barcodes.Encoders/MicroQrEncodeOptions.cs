namespace Chuvadi.Barcodes.Encoders;

/// <summary>Options for <see cref="MicroQrEncoder"/>. Immutable; use <c>with</c> to change a copy.</summary>
public sealed record MicroQrEncodeOptions
{
    /// <summary>Gets the default options.</summary>
    public static MicroQrEncodeOptions Default { get; } = new();

    /// <summary>
    /// Gets the error-correction level. Default <see cref="MicroQrErrorCorrectionLevel.L"/>.
    /// <see cref="MicroQrErrorCorrectionLevel.DetectionOnly"/> means M1 (the only version without correction);
    /// any other level never selects M1.
    /// </summary>
    public MicroQrErrorCorrectionLevel ErrorCorrection { get; init; } = MicroQrErrorCorrectionLevel.L;

    /// <summary>Gets an exact version (1–4 for M1–M4), or <see langword="null"/> for the smallest that fits. Version 1 requires <see cref="MicroQrErrorCorrectionLevel.DetectionOnly"/>.</summary>
    public int? Version { get; init; }

    /// <summary>Gets a fixed mask (0–3), or <see langword="null"/> to choose automatically.</summary>
    public int? Mask { get; init; }

    /// <summary>Gets how text is turned into bytes: <see cref="QrCharacterSet.Auto"/> and <see cref="QrCharacterSet.Latin1"/> mean ISO-8859-1; <see cref="QrCharacterSet.ShiftJis"/> uses Kanji mode where it can. <see cref="QrCharacterSet.Utf8"/> is not available (Micro QR has no ECI).</summary>
    public QrCharacterSet CharacterSet { get; init; } = QrCharacterSet.Auto;
}
