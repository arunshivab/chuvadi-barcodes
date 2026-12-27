using System;
using System.Text;

namespace Chuvadi.Barcodes.Decoders.Text;

/// <summary>How one ECI's bytes become text, strictly (Rule 5 B-56).</summary>
internal sealed class CharacterSet
{
    private static readonly CharacterSet Latin1Set = new("ISO-8859-1", Encoding.Latin1, null, null);
    private static readonly CharacterSet Utf8Set = new("UTF-8", new UTF8Encoding(false, true), null, null);
    private static readonly CharacterSet[] Cache = new CharacterSet[1000];

    // ISO 646 invariant set: ASCII without its 12 national-variant positions (# $ @ [ \ ] ^ ` { | } ~).
    private static readonly ulong[] Iso646Invariant = Invariant();

    private readonly Encoding? _encoding;
    private readonly ulong[]? _defined;
    private readonly string? _table;

    private CharacterSet(string name, Encoding? encoding, ulong[]? defined, string? note, string? table = null)
    {
        Name = name;
        _encoding = encoding;
        _defined = defined;
        Note = note;
        _table = table;
    }

    public string Name { get; }

    public string? Note { get; }

    public static CharacterSet Latin1 => Latin1Set;

    public static CharacterSet Utf8 => Utf8Set;

    public static CharacterSet ShiftJis { get; } = CodePage("Shift JIS (code page 932)", 932);

    /// <summary>The character set for an ECI assignment, or null when it can't be decoded here. 899 is handled by the caller (binary).</summary>
    public static CharacterSet? ForEci(int eci)
    {
        if (eci < 0 || eci >= Cache.Length)
        {
            return null;
        }

        CharacterSet? cached = System.Threading.Volatile.Read(ref Cache[eci]);
        if (cached is not null)
        {
            return cached;
        }

        CharacterSet? created = Create(eci);
        if (created is not null)
        {
            System.Threading.Volatile.Write(ref Cache[eci], created);
        }

        return created;
    }

    /// <summary>Decodes strictly; returns the offset of the first invalid byte on failure.</summary>
    public bool TryDecode(ReadOnlySpan<byte> bytes, out string text, out int invalidAt)
    {
        if (_table is not null)
        {
            char[] chars = new char[bytes.Length];
            for (int i = 0; i < bytes.Length; i++)
            {
                char c = _table[bytes[i]];
                if (c == SingleByteTables.Undefined)
                {
                    text = string.Empty;
                    invalidAt = i;
                    return false;
                }

                chars[i] = c;
            }

            text = new string(chars);
            invalidAt = -1;
            return true;
        }

        if (_defined is not null)
        {
            for (int i = 0; i < bytes.Length; i++)
            {
                byte b = bytes[i];
                if ((_defined[b >> 6] & (1UL << (b & 63))) == 0)
                {
                    text = string.Empty;
                    invalidAt = i;
                    return false;
                }
            }
        }

        try
        {
            text = _encoding!.GetString(bytes);
            invalidAt = -1;
            return true;
        }
        catch (DecoderFallbackException error)
        {
            text = string.Empty;
            invalidAt = Math.Clamp(error.Index, 0, Math.Max(0, bytes.Length - 1));
            return false;
        }
    }

    private static CharacterSet? Create(int eci) => eci switch
    {
        0 or 2 => CodePage("Code page 437", 437),
        1 or 3 => Latin1Set,
        >= 4 and <= 11 => CodePage($"ISO-8859-{eci - 2}", 28590 + eci - 2),
        13 => CodePage("ISO-8859-11, decoded with Windows code page 874", 874),
        15 => CodePage("ISO-8859-13", 28603),
        17 => CodePage("ISO-8859-15", 28605),
        20 => ShiftJis,
        21 => CodePage("Windows-1250", 1250),
        22 => CodePage("Windows-1251", 1251),
        23 => CodePage("Windows-1252", 1252),
        24 => CodePage("Windows-1256", 1256),
        25 => new CharacterSet("UTF-16BE", new UnicodeEncoding(true, false, true), null, null),
        26 => Utf8Set,
        27 => new CharacterSet("US-ASCII", Encoding.GetEncoding("us-ascii", EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback), null, null),
        28 => CodePage("Big5, decoded with Windows code page 950", 950),
        29 => CodePage("GB 2312, decoded with Windows code page 936", 936),
        30 => CodePage("KS X 1001, decoded with Windows code page 949", 949),
        31 => CodePage("GBK, decoded with Windows code page 936", 936),
        32 => CodePage("GB 18030", 54936),
        33 => new CharacterSet("UTF-16LE", new UnicodeEncoding(false, false, true), null, null),
        34 => new CharacterSet("UTF-32BE", new UTF32Encoding(true, false, true), null, null),
        35 => new CharacterSet("UTF-32LE", new UTF32Encoding(false, false, true), null, null),
        170 => new CharacterSet("ISO 646 invariant", Encoding.GetEncoding("us-ascii", EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback), Iso646Invariant, null),
        _ => null,
    };

    /// <summary>
    /// Single-byte pages decode through our own tables from the Unicode mapping files (exact,
    /// with undefined bytes rejected: U-21, T3-6); multi-byte pages through the BCL's code pages
    /// with exception fallbacks (strict).
    /// </summary>
    private static CharacterSet CodePage(string name, int codePage)
    {
        string? table = SingleByteTables.For(codePage);
        if (table is not null)
        {
            return new CharacterSet(name, null, null, null, table);
        }

        Encoding encoding = CodePagesEncodingProvider.Instance.GetEncoding(codePage, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback)
            ?? throw new InvalidOperationException($"Code page {codePage} is not available.");
        return new CharacterSet(name, encoding, null, null);
    }

    private static ulong[] Invariant()
    {
        ulong[] bits = [ulong.MaxValue, ulong.MaxValue, 0, 0];
        foreach (int variant in new[] { 0x23, 0x24, 0x40, 0x5B, 0x5C, 0x5D, 0x5E, 0x60, 0x7B, 0x7C, 0x7D, 0x7E })
        {
            bits[variant >> 6] &= ~(1UL << (variant & 63));
        }

        return bits;
    }
}
