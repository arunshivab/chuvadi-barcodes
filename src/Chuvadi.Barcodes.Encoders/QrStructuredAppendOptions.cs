namespace Chuvadi.Barcodes.Encoders;

/// <summary>Options for <see cref="QrEncoder.EncodeStructuredAppend(string, QrStructuredAppendOptions?, System.Threading.CancellationToken)"/>. Immutable.</summary>
public sealed record QrStructuredAppendOptions
{
    /// <summary>Gets the default options.</summary>
    public static QrStructuredAppendOptions Default { get; } = new();

    /// <summary>Gets the error-correction level of every symbol. Default <see cref="QrErrorCorrectionLevel.M"/>.</summary>
    public QrErrorCorrectionLevel ErrorCorrection { get; init; } = QrErrorCorrectionLevel.M;

    /// <summary>Gets the largest version any symbol may use (1–40). Default 40. All symbols of a set share one version.</summary>
    public int MaxVersion { get; init; } = 40;

    /// <summary>Gets a fixed number of symbols (2–16), or <see langword="null"/> for the smallest number that fits at <see cref="MaxVersion"/>.</summary>
    public int? Count { get; init; }

    /// <summary>Gets a fixed mask (0–7) for every symbol, or <see langword="null"/> to choose per symbol.</summary>
    public int? Mask { get; init; }

    /// <summary>Gets how text is turned into bytes. Default <see cref="QrCharacterSet.Auto"/>.</summary>
    public QrCharacterSet CharacterSet { get; init; } = QrCharacterSet.Auto;
}
