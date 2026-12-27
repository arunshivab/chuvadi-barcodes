namespace Chuvadi.Barcodes.Encoders;

/// <summary>Options for <see cref="QrEncoder"/>. Immutable; use <c>with</c> to change a copy.</summary>
public sealed record QrEncodeOptions
{
    /// <summary>Gets the default options.</summary>
    public static QrEncodeOptions Default { get; } = new();

    /// <summary>Gets the error-correction level. Default <see cref="QrErrorCorrectionLevel.M"/>.</summary>
    public QrErrorCorrectionLevel ErrorCorrection { get; init; } = QrErrorCorrectionLevel.M;

    /// <summary>Gets an exact version (1–40), or <see langword="null"/> to use the smallest version from <see cref="MinVersion"/> to <see cref="MaxVersion"/> that fits. Can't be combined with those two.</summary>
    public int? Version { get; init; }

    /// <summary>Gets the smallest version allowed (1–40), or <see langword="null"/> for 1.</summary>
    public int? MinVersion { get; init; }

    /// <summary>Gets the largest version allowed (1–40), or <see langword="null"/> for 40.</summary>
    public int? MaxVersion { get; init; }

    /// <summary>Gets a fixed mask (0–7), or <see langword="null"/> to choose the mask with the lowest penalty.</summary>
    public int? Mask { get; init; }

    /// <summary>Gets how text is turned into bytes. Only <see cref="QrCharacterSet.Auto"/> is allowed with the byte and segment overloads. Default <see cref="QrCharacterSet.Auto"/>.</summary>
    public QrCharacterSet CharacterSet { get; init; } = QrCharacterSet.Auto;

    /// <summary>Gets the FNC1 mode. Default <see cref="QrFnc1Mode.None"/>.</summary>
    public QrFnc1Mode Fnc1 { get; init; } = QrFnc1Mode.None;

    /// <summary>Gets the AIM application indicator for <see cref="QrFnc1Mode.Aim"/>: two digits <c>"00"</c>–<c>"99"</c> or one ASCII letter. Must be <see langword="null"/> otherwise.</summary>
    public string? AimApplicationIndicator { get; init; }

    /// <summary>Gets whether to raise the error-correction level when that doesn't make the symbol larger. Default <see langword="false"/>: the requested level is exactly what is encoded.</summary>
    public bool BoostErrorCorrection { get; init; }
}
