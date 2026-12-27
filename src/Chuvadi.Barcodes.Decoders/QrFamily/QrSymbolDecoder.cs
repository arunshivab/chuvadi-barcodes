using System;
using System.Threading;
using Chuvadi.Barcodes.Decoders.Text;
using Chuvadi.Barcodes.ErrorCorrection;
using Chuvadi.Barcodes.QrFamily;

namespace Chuvadi.Barcodes.Decoders.QrFamily;

/// <summary>Decodes a sampled QR module grid: format and version information, unmasking, codeword order, error correction, bit stream.</summary>
internal static class QrSymbolDecoder
{
    private const int MaxFormatDistance = 3;
    private const int MaxVersionDistance = 3;

    // Data-module order of each version (free modules in placement order), built on first use.
    private static readonly int[]?[] Orders = new int[]?[41];

    /// <summary>Reads the version information blocks (versions ≥ 7). Returns 0 when neither copy is within 3 bits.</summary>
    public static int ReadVersion(ModuleSamples samples)
    {
        int best = 0;
        int bestDistance = MaxVersionDistance + 1;
        for (int copy = 0; copy < 2; copy++)
        {
            int raw = 0;
            (int Row, int Col)[] positions = QrFormatInfo.VersionPositions(samples.Size, copy);
            for (int bit = 0; bit < 18; bit++)
            {
                if (samples[positions[bit].Row, positions[bit].Col])
                {
                    raw |= 1 << bit;
                }
            }

            (int version, int distance) = QrFormatInfo.NearestVersion(raw);
            if (distance < bestDistance)
            {
                best = version;
                bestDistance = distance;
            }
        }

        return best;
    }

    /// <summary>Decodes a grid whose size is 4·version + 17.</summary>
    /// <returns>The content, or null when any stage fails.</returns>
    public static SymbolContent? Decode(ModuleSamples samples, DefaultTextEncoding policy, CancellationToken cancellationToken)
    {
        int n = samples.Size;
        if ((n - 17) % 4 != 0 || n < 21 || n > 177)
        {
            return null;
        }

        int version = (n - 17) / 4;
        if (version >= 7 && ReadVersion(samples) != version)
        {
            return null;
        }

        (QrErrorCorrectionLevel level, int mask, int formatDistance) = ReadFormat(samples);
        if (formatDistance > MaxFormatDistance)
        {
            return null;
        }

        int[] order = Order(version);
        BlockLayout blocks = QrVersionFacts.GetBlocks(version, level);
        int total = blocks.TotalCodewords;
        byte[] codewords = new byte[total];
        int[] unsureModules = new int[total];
        for (int k = 0; k < total * 8; k++)
        {
            int row = order[k] / n;
            int col = order[k] % n;
            bool dark = samples[row, col] ^ QrMasks.Flips(mask, row, col);
            if (dark)
            {
                codewords[k >> 3] |= (byte)(0x80 >> (k & 7));
            }

            if (samples.IsUnsure(row, col))
            {
                unsureModules[k >> 3]++;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        byte[]? data = Correct(codewords, unsureModules, blocks, Reserved(version, level), out int corrected, out int erased, cancellationToken);
        if (data is null)
        {
            return null;
        }

        ParsedStream? stream = QrStreamParser.Parse(data, StreamLayout.ForQr(version));
        if (stream is null)
        {
            return null;
        }

        (string? text, TextDecodingFailure? error, TextSource source) = TextAssembler.Decode(stream.Segments, policy);
        return new SymbolContent
        {
            Version = version,
            Mask = mask,
            QrLevel = level,
            Bytes = stream.Bytes(),
            Segments = stream.Segments,
            Text = text,
            TextError = error,
            TextSource = source,
            NonStandardPadding = stream.NonStandardPadding,
            FirstEci = stream.FirstEci,
            Fnc1 = stream.Fnc1,
            AimApplicationIndicator = stream.AimApplicationIndicator,
            StructuredAppend = stream.StructuredAppend,
            CorrectedCodewords = corrected,
            ErasedCodewords = erased,
        };
    }

    /// <summary>Both format copies; the copy nearer to a valid codeword wins (Rule 5 B-46).</summary>
    public static (QrErrorCorrectionLevel Level, int Mask, int Distance) ReadFormat(ModuleSamples samples)
    {
        (QrErrorCorrectionLevel, int, int) best = (QrErrorCorrectionLevel.M, 0, 16);
        for (int copy = 0; copy < 2; copy++)
        {
            (int Row, int Col)[] positions = QrFormatInfo.FormatPositions(samples.Size, copy);
            int raw = 0;
            for (int i = 0; i < 15; i++)
            {
                raw = (raw << 1) | (samples[positions[i].Row, positions[i].Col] ? 1 : 0);
            }

            (QrErrorCorrectionLevel level, int mask, int distance) = QrFormatInfo.NearestFormat(raw);
            if (distance < best.Item3)
            {
                best = (level, mask, distance);
            }
        }

        return best;
    }

    /// <summary>
    /// Misdecode protection p (Rule 5 B-47a, D-431 Q-23): version 1 from the free correctable
    /// counts (L 3, M 2, Q 1, H 1); versions 2 and 3: 3; others 0.
    /// </summary>
    internal static int Reserved(int version, QrErrorCorrectionLevel level) => version switch
    {
        1 => level switch
        {
            QrErrorCorrectionLevel.L => 3,
            QrErrorCorrectionLevel.M => 2,
            _ => 1,
        },
        2 or 3 => 3,
        _ => 0,
    };

    /// <summary>De-interleaves (the inverse of the encoder's column-by-column order), corrects each block and joins the data codewords.</summary>
    private static byte[]? Correct(byte[] codewords, int[] unsureModules, BlockLayout layout, int reserved, out int corrected, out int erased, CancellationToken cancellationToken)
    {
        corrected = 0;
        erased = 0;
        int blocks = layout.BlockCount;
        int[] dataLength = new int[blocks];
        for (int b = 0; b < blocks; b++)
        {
            dataLength[b] = b < layout.ShortBlocks ? layout.ShortBlockData : layout.LongBlockData;
        }

        byte[][] block = new byte[blocks][];
        int[][] source = new int[blocks][];
        for (int b = 0; b < blocks; b++)
        {
            block[b] = new byte[dataLength[b] + layout.CheckPerBlock];
            source[b] = new int[block[b].Length];
        }

        int k = 0;
        int longest = Math.Max(layout.ShortBlockData, layout.LongBlocks > 0 ? layout.LongBlockData : 0);
        for (int column = 0; column < longest; column++)
        {
            for (int b = 0; b < blocks; b++)
            {
                if (column < dataLength[b])
                {
                    source[b][column] = k;
                    block[b][column] = codewords[k++];
                }
            }
        }

        for (int column = 0; column < layout.CheckPerBlock; column++)
        {
            for (int b = 0; b < blocks; b++)
            {
                source[b][dataLength[b] + column] = k;
                block[b][dataLength[b] + column] = codewords[k++];
            }
        }

        byte[] data = new byte[layout.DataCodewords];
        int at = 0;
        Span<int> erasures = stackalloc int[256];
        for (int b = 0; b < blocks; b++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int e = 0;
            for (int i = 0; i < block[b].Length; i++)
            {
                // A codeword is an erasure when at least 3 of its 8 modules were sampled as unsure.
                if (unsureModules[source[b][i]] >= 3 && e < layout.CheckPerBlock - Math.Max(reserved, ReedSolomonDecoder.ErasureReserve))
                {
                    erasures[e++] = i;
                }
            }

            ReedSolomonOutcome outcome = ReedSolomonDecoder.Correct(block[b], layout.CheckPerBlock, erasures[..e], reserved);
            if (!outcome.Success)
            {
                return null;
            }

            corrected += outcome.Errors;
            erased += outcome.Erasures;
            block[b].AsSpan(0, dataLength[b]).CopyTo(data.AsSpan(at));
            at += dataLength[b];
        }

        return data;
    }

    private static int[] Order(int version)
    {
        int[]? cached = Volatile.Read(ref Orders[version]);
        if (cached is not null)
        {
            return cached;
        }

        int[] built = QrLayout.PlacementOrder(QrLayout.CreateGrid(version), 6);
        Volatile.Write(ref Orders[version], built);
        return built;
    }
}
