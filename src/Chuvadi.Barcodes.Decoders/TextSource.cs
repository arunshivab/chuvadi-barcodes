namespace Chuvadi.Barcodes.Decoders;

/// <summary>Where the interpretation behind <see cref="BarcodeResult.Text"/> came from.</summary>
public enum TextSource
{
    /// <summary>An ECI in the symbol named the character set.</summary>
    Eci = 0,

    /// <summary>The data is Kanji mode only (Shift JIS by definition), with numeric or alphanumeric data at most.</summary>
    KanjiMode = 1,

    /// <summary>No ECI: the specification's default, ISO-8859-1 (plain ASCII for numeric and alphanumeric data). Used with <see cref="DefaultTextEncoding.Latin1"/>, and by <see cref="DefaultTextEncoding.Utf8IfValid"/> when the bytes aren't UTF-8.</summary>
    SpecDefault = 2,

    /// <summary>No ECI: the bytes were valid UTF-8 with multi-byte sequences, so <see cref="DefaultTextEncoding.Utf8IfValid"/> read them as UTF-8.</summary>
    Utf8Heuristic = 3,
}
