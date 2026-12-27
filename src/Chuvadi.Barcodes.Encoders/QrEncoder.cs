using System;
using System.Collections.Generic;
using System.Threading;
using Chuvadi.Barcodes.Encoders.QrFamily;

namespace Chuvadi.Barcodes.Encoders;

/// <summary>Encodes data as QR Code Model 2 symbols.</summary>
public static class QrEncoder
{
    /// <summary>The most UTF-16 units any single QR symbol can carry (numeric mode, version 40-L).</summary>
    internal const int MaxTextLength = 7089;

    /// <summary>The most bytes any single QR symbol can carry (byte mode, version 40-L).</summary>
    internal const int MaxByteLength = 2953;

    /// <summary>Encodes text.</summary>
    /// <param name="text">The text, passed through exactly as given.</param>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="QrEncodeOptions.Default"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The symbol.</returns>
    /// <exception cref="BarcodeEncodingException">The text can't be encoded as asked.</exception>
    /// <exception cref="ArgumentException">An option is invalid.</exception>
    public static QrSymbol Encode(string text, QrEncodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        options ??= QrEncodeOptions.Default;
        (int min, int max) = ValidateOptions(options);
        if (text.Length > MaxTextLength)
        {
            throw TooLong();
        }

        cancellationToken.ThrowIfCancellationRequested();
        (DataUnits units, int eci, bool kanji) = TextUnits(text, options.CharacterSet, options.Fnc1 == QrFnc1Mode.Gs1);
        return EncodeUnits(units, eci, kanji, options, min, max, null, cancellationToken);
    }

    /// <summary>Encodes bytes. No ECI is written; the bytes are carried exactly.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="QrEncodeOptions.Default"/>. <see cref="QrEncodeOptions.CharacterSet"/> must be <see cref="QrCharacterSet.Auto"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The symbol.</returns>
    /// <exception cref="BarcodeEncodingException">The data doesn't fit.</exception>
    /// <exception cref="ArgumentException">An option is invalid.</exception>
    public static QrSymbol Encode(ReadOnlySpan<byte> data, QrEncodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= QrEncodeOptions.Default;
        (int min, int max) = ValidateOptions(options);
        RequireAutoCharset(options.CharacterSet);
        if (data.Length > MaxByteLength)
        {
            throw TooLong();
        }

        cancellationToken.ThrowIfCancellationRequested();
        DataUnits units = DataUnits.FromBytes(data, options.Fnc1 == QrFnc1Mode.Gs1);
        return EncodeUnits(units, -1, false, options, min, max, null, cancellationToken);
    }

    /// <summary>Encodes explicit segments exactly as given (no re-segmentation).</summary>
    /// <param name="segments">The segments, in order.</param>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="QrEncodeOptions.Default"/>. <see cref="QrEncodeOptions.CharacterSet"/> must be <see cref="QrCharacterSet.Auto"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The symbol.</returns>
    /// <exception cref="BarcodeEncodingException">The segments don't fit.</exception>
    /// <exception cref="ArgumentException">An option or segment is invalid.</exception>
    public static QrSymbol Encode(IReadOnlyList<QrSegment> segments, QrEncodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(segments);
        options ??= QrEncodeOptions.Default;
        (int min, int max) = ValidateOptions(options);
        RequireAutoCharset(options.CharacterSet);
        List<QrSegment> list = new(segments.Count);
        for (int i = 0; i < segments.Count; i++)
        {
            list.Add(segments[i] ?? throw new ArgumentException($"Segment {i} is null.", nameof(segments)));
        }

        cancellationToken.ThrowIfCancellationRequested();
        HeaderPlan headers = new(null, -1, options.Fnc1, options.AimApplicationIndicator);
        for (int version = min; version <= max; version++)
        {
            int band = Segmenter.BandOf(version);
            if (!AllCountsFit(list, band))
            {
                continue;
            }

            int bits = headers.Bits + SumBits(list, band);
            if (bits <= QrAssembler.DataCapacityBits(version, options.ErrorCorrection))
            {
                return Assemble(list, headers, version, Boost(options, version, bits), options.Mask, null, cancellationToken);
            }
        }

        throw TooLong();
    }

    /// <summary>Encodes text as a structured-append set of 2 to 16 symbols sharing one version.</summary>
    /// <param name="text">The text, passed through exactly as given.</param>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="QrStructuredAppendOptions.Default"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The symbols, in index order.</returns>
    /// <exception cref="BarcodeEncodingException">The text can't be encoded as asked.</exception>
    /// <exception cref="ArgumentException">An option is invalid.</exception>
    public static IReadOnlyList<QrSymbol> EncodeStructuredAppend(string text, QrStructuredAppendOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        options ??= QrStructuredAppendOptions.Default;
        ValidateStructuredAppend(options);
        if (text.Length > 16 * MaxTextLength)
        {
            throw TooLong();
        }

        cancellationToken.ThrowIfCancellationRequested();
        (DataUnits units, int eci, bool kanji) = TextUnits(text, options.CharacterSet, false);
        return QrStructuredAppendWriter.Encode(units, eci, kanji, options, cancellationToken);
    }

    /// <summary>Encodes bytes as a structured-append set of 2 to 16 symbols sharing one version.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="QrStructuredAppendOptions.Default"/>. <see cref="QrStructuredAppendOptions.CharacterSet"/> must be <see cref="QrCharacterSet.Auto"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The symbols, in index order.</returns>
    /// <exception cref="BarcodeEncodingException">The data can't be encoded as asked.</exception>
    /// <exception cref="ArgumentException">An option is invalid.</exception>
    public static IReadOnlyList<QrSymbol> EncodeStructuredAppend(ReadOnlySpan<byte> data, QrStructuredAppendOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= QrStructuredAppendOptions.Default;
        ValidateStructuredAppend(options);
        RequireAutoCharset(options.CharacterSet);
        if (data.Length > 16 * MaxByteLength)
        {
            throw TooLong();
        }

        cancellationToken.ThrowIfCancellationRequested();
        return QrStructuredAppendWriter.Encode(DataUnits.FromBytes(data, false), -1, false, options, cancellationToken);
    }

    internal static QrSymbol EncodeUnits(DataUnits units, int eci, bool kanji, QrEncodeOptions options, int min, int max, QrStructuredAppendInfo? structuredAppend, CancellationToken cancellationToken)
    {
        HeaderPlan headers = new(structuredAppend, eci, options.Fnc1, options.AimApplicationIndicator);
        int lastBand = -1;
        List<UnitRun>? runs = null;
        int contentBits = 0;
        for (int version = min; version <= max; version++)
        {
            int band = Segmenter.BandOf(version);
            if (band != lastBand)
            {
                cancellationToken.ThrowIfCancellationRequested();
                (runs, contentBits) = Segmenter.Plan(units, band, kanji);
                lastBand = band;
            }

            int bits = headers.Bits + contentBits;
            if (bits <= QrAssembler.DataCapacityBits(version, options.ErrorCorrection))
            {
                List<QrSegment> segments = QrBitStream.ToSegments(units, runs!);
                if (!AllCountsFit(segments, band))
                {
                    continue;
                }

                return Assemble(segments, headers, version, Boost(options, version, bits), options.Mask, structuredAppend, cancellationToken);
            }
        }

        throw TooLong();
    }

    /// <summary>Splits text into units for a character set and returns the ECI to write (-1 for none).</summary>
    internal static (DataUnits Units, int Eci, bool Kanji) TextUnits(string text, QrCharacterSet characterSet, bool gs1)
    {
        bool latin1 = true;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 >= text.Length || !char.IsLowSurrogate(text[i + 1]))
                {
                    throw LoneSurrogate(i);
                }

                latin1 = false;
                i++;
            }
            else if (char.IsLowSurrogate(c))
            {
                throw LoneSurrogate(i);
            }
            else if (c > 0xFF)
            {
                latin1 = false;
            }
        }

        switch (characterSet)
        {
            case QrCharacterSet.Latin1:
                if (!latin1)
                {
                    int bad = FirstNonLatin1(text);
                    throw new BarcodeEncodingException(BarcodeEncodingFailure.UnencodableCharacter, bad, $"The character at index {bad} is not in ISO-8859-1.");
                }

                return (DataUnits.FromText(text, false, gs1), -1, false);
            case QrCharacterSet.Utf8:
                return (DataUnits.FromText(text, true, gs1), 26, false);
            case QrCharacterSet.ShiftJis:
                {
                    DataUnits units = DataUnits.FromShiftJisText(text, gs1);
                    return (units, ShiftJisEci(units), true);
                }

            default:
                return latin1 ? (DataUnits.FromText(text, false, gs1), -1, false) : (DataUnits.FromText(text, true, gs1), 26, false);
        }
    }

    internal static QrSymbol Assemble(List<QrSegment> segments, HeaderPlan headers, int version, QrErrorCorrectionLevel level, int? mask, QrStructuredAppendInfo? structuredAppend, CancellationToken cancellationToken)
    {
        int band = Segmenter.BandOf(version);
        BitSink stream = new();
        headers.Write(stream);
        foreach (QrSegment segment in segments)
        {
            QrBitStream.WriteSegment(stream, segment, band);
        }

        (BitMatrix matrix, int usedMask) = QrAssembler.Build(stream, version, level, mask, cancellationToken);
        List<QrSegment> reported = [];
        if (headers.Eci >= 0)
        {
            reported.Add(QrSegment.Eci(headers.Eci));
        }

        reported.AddRange(segments);
        return new QrSymbol(matrix, version, level, usedMask, QrSymbol.Freeze(reported), structuredAppend);
    }

    internal static BarcodeEncodingException TooLong() =>
        new(BarcodeEncodingFailure.DataTooLong, -1, "The data does not fit in the largest symbol the options allow.");

    internal static void RequireAutoCharset(QrCharacterSet characterSet)
    {
        if (characterSet != QrCharacterSet.Auto)
        {
            throw new ArgumentException("CharacterSet applies to text only; it must be Auto for bytes and segments.", nameof(characterSet));
        }
    }

    internal static void RequireMask(int? mask, int count)
    {
        if (mask is int m && (m < 0 || m >= count))
        {
            throw new ArgumentOutOfRangeException(nameof(mask), m, $"Mask must be 0 to {count - 1}.");
        }
    }

    private static int ShiftJisEci(DataUnits units)
    {
        // D-431 Q-16 (b): write the Shift JIS ECI only when a byte-mode unit could be read
        // differently under the Latin-1 default: a byte >= 0x80, or 0x5C / 0x7E.
        // The ECI number (20) comes from the ECI table (Wikipedia "Extended Channel Interpretation").
        List<byte> bytes = [];
        for (int u = 0; u < units.Count; u++)
        {
            if (units.KanjiValue(u) >= 0)
            {
                continue;
            }

            bytes.Clear();
            units.CopyBytes(u, u + 1, bytes);
            foreach (byte b in bytes)
            {
                if (b >= 0x80 || b == 0x5C || b == 0x7E)
                {
                    return 20;
                }
            }
        }

        return -1;
    }

    private static int FirstNonLatin1(string text)
    {
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] > 0xFF)
            {
                return i;
            }
        }

        return -1;
    }

    private static BarcodeEncodingException LoneSurrogate(int index) =>
        new(BarcodeEncodingFailure.LoneSurrogate, index, $"The UTF-16 surrogate at index {index} is not part of a valid pair.");

    private static (int Min, int Max) ValidateOptions(QrEncodeOptions options)
    {
        if (options.Version is int exact)
        {
            if (options.MinVersion is not null || options.MaxVersion is not null)
            {
                throw new ArgumentException("Version can't be combined with MinVersion or MaxVersion.", nameof(options));
            }

            RequireVersion(exact, nameof(QrEncodeOptions.Version));
            ValidateCommon(options);
            return (exact, exact);
        }

        int min = options.MinVersion ?? 1;
        int max = options.MaxVersion ?? 40;
        RequireVersion(min, nameof(QrEncodeOptions.MinVersion));
        RequireVersion(max, nameof(QrEncodeOptions.MaxVersion));
        if (min > max)
        {
            throw new ArgumentException("MinVersion is greater than MaxVersion.", nameof(options));
        }

        ValidateCommon(options);
        return (min, max);
    }

    private static void ValidateCommon(QrEncodeOptions options)
    {
        RequireMask(options.Mask, 8);
        RequireLevel(options.ErrorCorrection);
        if (!Enum.IsDefined(options.CharacterSet))
        {
            throw new ArgumentOutOfRangeException(nameof(options), options.CharacterSet, "Unknown character set.");
        }

        HeaderPlan.Validate(options.Fnc1, options.AimApplicationIndicator);
    }

    private static void ValidateStructuredAppend(QrStructuredAppendOptions options)
    {
        RequireVersion(options.MaxVersion, nameof(QrStructuredAppendOptions.MaxVersion));
        RequireMask(options.Mask, 8);
        RequireLevel(options.ErrorCorrection);
        if (options.Count is int count && (count < 2 || count > 16))
        {
            throw new ArgumentOutOfRangeException(nameof(options), count, "Count must be 2 to 16.");
        }

        if (!Enum.IsDefined(options.CharacterSet))
        {
            throw new ArgumentOutOfRangeException(nameof(options), options.CharacterSet, "Unknown character set.");
        }
    }

    private static void RequireLevel(QrErrorCorrectionLevel level)
    {
        if (!Enum.IsDefined(level))
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, "Unknown error-correction level.");
        }
    }

    private static void RequireVersion(int version, string name)
    {
        if (version < 1 || version > 40)
        {
            throw new ArgumentOutOfRangeException(name, version, "Version must be 1 to 40.");
        }
    }

    private static QrErrorCorrectionLevel Boost(QrEncodeOptions options, int version, int bits)
    {
        QrErrorCorrectionLevel level = options.ErrorCorrection;
        if (!options.BoostErrorCorrection)
        {
            return level;
        }

        for (QrErrorCorrectionLevel higher = QrErrorCorrectionLevel.H; higher > level; higher--)
        {
            if (bits <= QrAssembler.DataCapacityBits(version, higher))
            {
                return higher;
            }
        }

        return level;
    }

    private static bool AllCountsFit(List<QrSegment> segments, int band)
    {
        foreach (QrSegment segment in segments)
        {
            if (!QrBitStream.CountFits(segment, band))
            {
                return false;
            }
        }

        return true;
    }

    private static int SumBits(List<QrSegment> segments, int band)
    {
        int bits = 0;
        foreach (QrSegment segment in segments)
        {
            bits += QrBitStream.SegmentBits(segment, band);
        }

        return bits;
    }
}
