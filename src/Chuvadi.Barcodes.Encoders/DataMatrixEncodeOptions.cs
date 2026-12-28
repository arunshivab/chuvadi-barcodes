namespace Chuvadi.Barcodes.Encoders;

/// <summary>Options for <see cref="DataMatrixEncoder"/>. Immutable; use <c>with</c> to change a copy. There is no error-correction option: the size fixes it (<see cref="DataMatrixSize.ErrorCorrectionCodewords"/>).</summary>
public sealed record DataMatrixEncodeOptions
{
    /// <summary>Gets the default options.</summary>
    public static DataMatrixEncodeOptions Default { get; } = new();

    /// <summary>Gets which sizes may be chosen. Not used when <see cref="Size"/> is set. Default <see cref="DataMatrixShape.Square"/>.</summary>
    public DataMatrixShape Shape { get; init; } = DataMatrixShape.Square;

    /// <summary>Gets an exact size, or <see langword="null"/> to use the smallest area that fits. Can't be combined with <see cref="MinSize"/> or <see cref="MaxSize"/>.</summary>
    public DataMatrixSize? Size { get; init; }

    /// <summary>Gets the smallest capacity allowed: only sizes with at least as many data codewords are used. Its shape doesn't matter. <see langword="null"/> for no limit.</summary>
    public DataMatrixSize? MinSize { get; init; }

    /// <summary>Gets the largest capacity allowed: only sizes with at most as many data codewords are used. Its shape doesn't matter. <see langword="null"/> for no limit.</summary>
    public DataMatrixSize? MaxSize { get; init; }

    /// <summary>Gets how text is turned into bytes. Only <see cref="DataMatrixCharacterSet.Auto"/> is allowed with the byte and segment overloads. Default <see cref="DataMatrixCharacterSet.Auto"/>.</summary>
    public DataMatrixCharacterSet CharacterSet { get; init; } = DataMatrixCharacterSet.Auto;

    /// <summary>Gets what happens to characters at the end of an explicit segment that its encodation can't finish there. No effect on text and bytes, which never leave any. Default <see cref="DataMatrixLeftoverHandling.Throw"/>.</summary>
    public DataMatrixLeftoverHandling LeftoverHandling { get; init; } = DataMatrixLeftoverHandling.Throw;

    /// <summary>Gets the FNC1 mode. Default <see cref="DataMatrixFnc1Mode.None"/>.</summary>
    public DataMatrixFnc1Mode Fnc1 { get; init; } = DataMatrixFnc1Mode.None;

    /// <summary>Gets the AIM application indicator for <see cref="DataMatrixFnc1Mode.Aim"/>: two digits <c>"00"</c>–<c>"99"</c> or one ASCII letter. Must be <see langword="null"/> otherwise.</summary>
    public string? AimApplicationIndicator { get; init; }

    /// <summary>Gets the macro. Can't be combined with <see cref="Fnc1"/>, <see cref="ReaderProgramming"/> or an ECI. Default <see cref="DataMatrixMacro.None"/>.</summary>
    public DataMatrixMacro Macro { get; init; } = DataMatrixMacro.None;

    /// <summary>Gets whether the symbol holds a message that programs the reader. Can't be combined with <see cref="Fnc1"/>, <see cref="Macro"/> or an ECI. Default <see langword="false"/>.</summary>
    public bool ReaderProgramming { get; init; }
}
