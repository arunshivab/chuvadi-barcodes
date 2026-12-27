using System;
using System.Collections.Generic;
using System.Threading;
using Chuvadi.Barcodes.Encoders.QrFamily;

namespace Chuvadi.Barcodes.Encoders;

/// <summary>Encodes data as Micro QR Code symbols (M1–M4). Micro QR has no ECI, FNC1 or structured append.</summary>
public static class MicroQrEncoder
{
    /// <summary>The most UTF-16 units any Micro QR symbol can carry (35 digits in M4-L).</summary>
    internal const int MaxTextLength = 35;

    /// <summary>Encodes text.</summary>
    /// <param name="text">The text, passed through exactly as given.</param>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="MicroQrEncodeOptions.Default"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The symbol.</returns>
    /// <exception cref="BarcodeEncodingException">The text can't be encoded as asked.</exception>
    /// <exception cref="ArgumentException">An option is invalid.</exception>
    public static MicroQrSymbol Encode(string text, MicroQrEncodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        options ??= MicroQrEncodeOptions.Default;
        (int min, int max) = Validate(options);
        if (options.CharacterSet == QrCharacterSet.Utf8)
        {
            throw new ArgumentException("Micro QR has no ECI, so UTF-8 can't be declared.", nameof(options));
        }

        if (text.Length > MaxTextLength)
        {
            throw QrEncoder.TooLong();
        }

        cancellationToken.ThrowIfCancellationRequested();
        QrCharacterSet charset = options.CharacterSet == QrCharacterSet.ShiftJis ? QrCharacterSet.ShiftJis : QrCharacterSet.Latin1;
        (DataUnits units, _, bool kanji) = QrEncoder.TextUnits(text, charset, false);
        return EncodeUnits(units, kanji, options, min, max, cancellationToken);
    }

    /// <summary>Encodes bytes (byte mode is available in M3 and M4 only).</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="MicroQrEncodeOptions.Default"/>. <see cref="MicroQrEncodeOptions.CharacterSet"/> must be <see cref="QrCharacterSet.Auto"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The symbol.</returns>
    /// <exception cref="BarcodeEncodingException">The data can't be encoded as asked.</exception>
    /// <exception cref="ArgumentException">An option is invalid.</exception>
    public static MicroQrSymbol Encode(ReadOnlySpan<byte> data, MicroQrEncodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= MicroQrEncodeOptions.Default;
        (int min, int max) = Validate(options);
        QrEncoder.RequireAutoCharset(options.CharacterSet);
        if (data.Length > MaxTextLength)
        {
            throw QrEncoder.TooLong();
        }

        cancellationToken.ThrowIfCancellationRequested();
        return EncodeUnits(DataUnits.FromBytes(data, false), false, options, min, max, cancellationToken);
    }

    /// <summary>Encodes explicit segments exactly as given. ECI segments are not allowed.</summary>
    /// <param name="segments">The segments, in order.</param>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="MicroQrEncodeOptions.Default"/>. <see cref="MicroQrEncodeOptions.CharacterSet"/> must be <see cref="QrCharacterSet.Auto"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The symbol.</returns>
    /// <exception cref="BarcodeEncodingException">The segments can't be encoded as asked.</exception>
    /// <exception cref="ArgumentException">An option or segment is invalid.</exception>
    public static MicroQrSymbol Encode(IReadOnlyList<QrSegment> segments, MicroQrEncodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(segments);
        options ??= MicroQrEncodeOptions.Default;
        (int min, int max) = Validate(options);
        QrEncoder.RequireAutoCharset(options.CharacterSet);
        List<QrSegment> list = new(segments.Count);
        for (int i = 0; i < segments.Count; i++)
        {
            QrSegment segment = segments[i] ?? throw new ArgumentException($"Segment {i} is null.", nameof(segments));
            if (segment.Mode == QrSegmentMode.Eci)
            {
                throw new BarcodeEncodingException(BarcodeEncodingFailure.FeatureNotAllowed, i, "Micro QR has no ECI.");
            }

            list.Add(segment);
        }

        cancellationToken.ThrowIfCancellationRequested();
        bool modeBlocked = false;
        for (int version = min; version <= max; version++)
        {
            int capacity = MicroQrFacts.DataBits(version, options.ErrorCorrection);
            if (capacity < 0)
            {
                continue;
            }

            int bits = 0;
            bool fits = true;
            foreach (QrSegment segment in list)
            {
                int segmentBits = QrBitStream.MicroSegmentBits(segment, version);
                if (segmentBits < 0)
                {
                    fits = false;
                    modeBlocked = true;
                    break;
                }

                bits += segmentBits;
            }

            if (fits && bits <= capacity)
            {
                return Assemble(list, version, options, cancellationToken);
            }
        }

        throw modeBlocked && max < 3
            ? new BarcodeEncodingException(BarcodeEncodingFailure.ModeNotAllowed, -1, "The versions allowed don't offer a mode the segments use.")
            : QrEncoder.TooLong();
    }

    private static MicroQrSymbol EncodeUnits(DataUnits units, bool kanji, MicroQrEncodeOptions options, int min, int max, CancellationToken cancellationToken)
    {
        bool modeBlocked = false;
        for (int version = min; version <= max; version++)
        {
            int capacity = MicroQrFacts.DataBits(version, options.ErrorCorrection);
            if (capacity < 0)
            {
                continue;
            }

            SegmentCosts costs = MicroQrFacts.Costs(version);
            if (!kanji)
            {
                costs = costs with { Kanji = -1 };
            }

            (List<UnitRun> runs, int bits) = Segmenter.Plan(units, costs);
            if (bits >= int.MaxValue / 2)
            {
                modeBlocked = true;
                continue;
            }

            if (bits <= capacity)
            {
                List<QrSegment> segments = QrBitStream.ToSegments(units, runs);
                if (SegmentsFit(segments, version))
                {
                    return Assemble(segments, version, options, cancellationToken);
                }
            }
        }

        throw modeBlocked && max < 3
            ? new BarcodeEncodingException(BarcodeEncodingFailure.ModeNotAllowed, -1, "The versions allowed can't carry these characters (byte and Kanji modes need M3 or M4).")
            : QrEncoder.TooLong();
    }

    private static bool SegmentsFit(List<QrSegment> segments, int version)
    {
        foreach (QrSegment segment in segments)
        {
            if (QrBitStream.MicroSegmentBits(segment, version) < 0)
            {
                return false;
            }
        }

        return true;
    }

    private static MicroQrSymbol Assemble(List<QrSegment> segments, int version, MicroQrEncodeOptions options, CancellationToken cancellationToken)
    {
        BitSink stream = new();
        foreach (QrSegment segment in segments)
        {
            QrBitStream.WriteMicroSegment(stream, segment, version);
        }

        (BitMatrix matrix, int mask) = MicroQrAssembler.Build(stream, version, options.ErrorCorrection, options.Mask, cancellationToken);
        return new MicroQrSymbol(matrix, version, options.ErrorCorrection, mask, QrSymbol.Freeze(segments));
    }

    private static (int Min, int Max) Validate(MicroQrEncodeOptions options)
    {
        if (!Enum.IsDefined(options.ErrorCorrection))
        {
            throw new ArgumentOutOfRangeException(nameof(options), options.ErrorCorrection, "Unknown error-correction level.");
        }

        if (!Enum.IsDefined(options.CharacterSet))
        {
            throw new ArgumentOutOfRangeException(nameof(options), options.CharacterSet, "Unknown character set.");
        }

        QrEncoder.RequireMask(options.Mask, 4);
        bool detectionOnly = options.ErrorCorrection == MicroQrErrorCorrectionLevel.DetectionOnly;
        if (options.Version is int version)
        {
            if (version < 1 || version > 4)
            {
                throw new ArgumentOutOfRangeException(nameof(options), version, "Version must be 1 to 4 (M1–M4).");
            }

            if ((version == 1) != detectionOnly)
            {
                throw new ArgumentException("M1 offers DetectionOnly only, and DetectionOnly exists only in M1.", nameof(options));
            }

            if (MicroQrFacts.DataBits(version, options.ErrorCorrection) < 0)
            {
                throw new ArgumentException($"M{version} does not offer level {options.ErrorCorrection}.", nameof(options));
            }

            return (version, version);
        }

        return detectionOnly ? (1, 1) : (2, 4);
    }
}
