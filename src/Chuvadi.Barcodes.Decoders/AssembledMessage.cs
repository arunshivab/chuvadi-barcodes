using System;
using System.Collections.Generic;

namespace Chuvadi.Barcodes.Decoders;

/// <summary>One structured-append message put together from its parts (Rule 5 B-53).</summary>
public sealed class AssembledMessage
{
    private readonly byte[] _bytes;

    internal AssembledMessage(int count, int parity, byte[] bytes, IReadOnlyList<int> missing, IReadOnlyList<int> conflicting, bool parityMatches, string? text, TextDecodingFailure? textError, TextSource textSource, IReadOnlyList<BarcodeResult> parts)
    {
        Count = count;
        Parity = parity;
        _bytes = bytes;
        MissingIndexes = missing;
        ConflictingIndexes = conflicting;
        ParityMatches = parityMatches;
        Text = text;
        TextError = textError;
        TextSource = textSource;
        Parts = parts;
    }

    /// <summary>Gets the number of symbols the set declares.</summary>
    public int Count { get; }

    /// <summary>Gets the parity byte the set declares.</summary>
    public int Parity { get; }

    /// <summary>Gets whether every part is present, none conflicts, and the parity matches.</summary>
    public bool Complete => MissingIndexes.Count == 0 && ConflictingIndexes.Count == 0 && ParityMatches;

    /// <summary>Gets the indexes (0-based) not found among the parts.</summary>
    public IReadOnlyList<int> MissingIndexes { get; }

    /// <summary>Gets the indexes read more than once with different content. They're reported, never resolved, and left out of <see cref="Bytes"/>.</summary>
    public IReadOnlyList<int> ConflictingIndexes { get; }

    /// <summary>Gets whether the XOR of <see cref="Bytes"/> equals <see cref="Parity"/> (meaningful only when no part is missing or conflicting).</summary>
    public bool ParityMatches { get; }

    /// <summary>Gets the payload: each usable part's bytes, unchanged, in index order.</summary>
    public ReadOnlyMemory<byte> Bytes => _bytes;

    /// <summary>Gets the text of a message with every part present and none conflicting, decoded across the parts as one stream; otherwise null.</summary>
    public string? Text { get; }

    /// <summary>Gets why <see cref="Text"/> is null for a message whose parts are all present; null otherwise.</summary>
    public TextDecodingFailure? TextError { get; }

    /// <summary>Gets where the text interpretation came from (see <see cref="BarcodeResult.TextSource"/>).</summary>
    public TextSource TextSource { get; }

    /// <summary>Gets the parts used, in index order (one per index; conflicting indexes left out).</summary>
    public IReadOnlyList<BarcodeResult> Parts { get; }
}
