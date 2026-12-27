using System.Collections.Generic;

namespace Chuvadi.Barcodes.Decoders;

/// <summary>What the bit stream of one symbol holds, before geometry is attached.</summary>
internal sealed class SymbolContent
{
    public int Version { get; init; }

    public int Mask { get; init; }

    public QrErrorCorrectionLevel? QrLevel { get; init; }

    public MicroQrErrorCorrectionLevel? MicroQrLevel { get; init; }

    public byte[] Bytes { get; init; } = [];

    public IReadOnlyList<DecodedSegment> Segments { get; init; } = [];

    public string? Text { get; init; }

    public TextDecodingFailure? TextError { get; init; }

    public TextSource TextSource { get; init; }

    public bool NonStandardPadding { get; init; }

    public int FirstEci { get; init; } = -1;

    public QrFnc1Mode Fnc1 { get; init; }

    public string? AimApplicationIndicator { get; init; }

    public QrStructuredAppendInfo? StructuredAppend { get; init; }

    public int CorrectedCodewords { get; init; }

    public int ErasedCodewords { get; init; }
}
