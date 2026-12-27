using System;
using System.Collections.Generic;
using Chuvadi.Barcodes.Decoders.Text;

namespace Chuvadi.Barcodes.Decoders;

/// <summary>Puts structured-append parts back together (Rule 5 B-53).</summary>
/// <remarks>
/// Parts are grouped by their declared (Count, Parity). Within a group, a part read twice with
/// the same bytes counts once; read with different bytes, its index is a conflict that is
/// reported and left out. Bytes inside a part are never changed, dropped or reordered. The
/// parity is checked as the XOR of every message byte (TRACE §4, U-9). Results without a
/// structured-append header are ignored. Messages come out ordered by parity, then count.
/// </remarks>
public static class QrStructuredAppendAssembler
{
    /// <summary>Assembles every message the parts belong to.</summary>
    /// <param name="parts">Results from <see cref="BarcodeReader"/>, from one image or several, in any order.</param>
    /// <param name="defaultTextEncoding">How byte data with no ECI becomes text, as in <see cref="ReadOptions.DefaultTextEncoding"/>.</param>
    /// <returns>One message per (Count, Parity) group.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="parts"/> is null or holds null.</exception>
    public static IReadOnlyList<AssembledMessage> Assemble(IEnumerable<BarcodeResult> parts, DefaultTextEncoding defaultTextEncoding = DefaultTextEncoding.Utf8IfValid)
    {
        ArgumentNullException.ThrowIfNull(parts);
        SortedDictionary<(int Parity, int Count), Dictionary<int, BarcodeResult?>> groups = [];
        foreach (BarcodeResult part in parts)
        {
            ArgumentNullException.ThrowIfNull(part, nameof(parts));
            if (part.StructuredAppend is not QrStructuredAppendInfo info)
            {
                continue;
            }

            if (!groups.TryGetValue((info.Parity, info.Count), out Dictionary<int, BarcodeResult?>? group))
            {
                group = [];
                groups[(info.Parity, info.Count)] = group;
            }

            if (!group.TryGetValue(info.Index, out BarcodeResult? existing))
            {
                group[info.Index] = part;
            }
            else if (existing is not null && !existing.Bytes.Span.SequenceEqual(part.Bytes.Span))
            {
                group[info.Index] = null; // conflict
            }
        }

        List<AssembledMessage> messages = [];
        foreach (((int parity, int count), Dictionary<int, BarcodeResult?> group) in groups)
        {
            List<int> missing = [];
            List<int> conflicting = [];
            List<BarcodeResult> used = [];
            List<byte> bytes = [];
            List<DecodedSegment> segments = [];
            for (int index = 0; index < count; index++)
            {
                if (!group.TryGetValue(index, out BarcodeResult? part))
                {
                    missing.Add(index);
                }
                else if (part is null)
                {
                    conflicting.Add(index);
                }
                else
                {
                    used.Add(part);
                    bytes.AddRange(part.Bytes.Span);
                    segments.AddRange(part.Qr?.Segments ?? []);
                }
            }

            int xor = 0;
            foreach (byte b in bytes)
            {
                xor ^= b;
            }

            string? text = null;
            TextDecodingFailure? error = null;
            TextSource source = TextSource.SpecDefault;
            if (missing.Count == 0 && conflicting.Count == 0)
            {
                (text, error, source) = TextAssembler.Decode(segments, defaultTextEncoding);
            }

            messages.Add(new AssembledMessage(count, parity, [.. bytes], missing, conflicting, xor == parity, text, error, source, used));
        }

        return messages;
    }
}
