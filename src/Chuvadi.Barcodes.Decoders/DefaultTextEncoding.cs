namespace Chuvadi.Barcodes.Decoders;

/// <summary>How byte-mode data with no ECI in force becomes text (Rule 5 B-56, D-431 Q-6).</summary>
public enum DefaultTextEncoding
{
    /// <summary>ISO-8859-1, the specification's default interpretation; never guesses.</summary>
    Latin1 = 0,

    /// <summary>UTF-8 when those bytes are valid UTF-8 and contain at least one multi-byte sequence; otherwise ISO-8859-1. A heuristic, reported as <see cref="TextSource.Utf8Heuristic"/>.</summary>
    Utf8IfValid = 1,
}
