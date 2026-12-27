using System;
using System.Collections.Generic;
using System.Linq;

namespace Chuvadi.Barcodes.Imaging.Tests.Support;

/// <summary>Splits a JPEG into segments (SOS includes its entropy-coded data) so tests can edit one at a time.</summary>
internal sealed class JpegSegments
{
    private JpegSegments(List<(int Marker, byte[] Bytes)> parts)
    {
        Parts = parts;
    }

    /// <summary>Gets the segments in order: marker, then the whole segment from its 0xFF.</summary>
    public List<(int Marker, byte[] Bytes)> Parts { get; }

    public static JpegSegments Parse(byte[] file)
    {
        List<(int, byte[])> parts = [(0xD8, file[..2])];
        int at = 2;
        while (at < file.Length)
        {
            int marker = file[at + 1];
            if (marker == 0xD9)
            {
                parts.Add((0xD9, file[at..(at + 2)]));
                break;
            }

            int length = (file[at + 2] << 8) | file[at + 3];
            int end = at + 2 + length;
            if (marker == 0xDA)
            {
                while (!(file[end] == 0xFF && file[end + 1] != 0 && (file[end + 1] < 0xD0 || file[end + 1] > 0xD7)))
                {
                    end++;
                }
            }

            parts.Add((marker, file[at..end]));
            at = end;
        }

        return new JpegSegments(parts);
    }

    public int IndexOf(int marker, int occurrence = 0) =>
        Parts.Select((p, i) => (p.Marker, i)).Where(p => p.Marker == marker).Skip(occurrence).First().i;

    public JpegSegments Edit(int marker, Action<byte[]> edit, int occurrence = 0)
    {
        edit(Parts[IndexOf(marker, occurrence)].Bytes);
        return this;
    }

    public JpegSegments Insert(int index, byte[] segment)
    {
        Parts.Insert(index, (segment[1], segment));
        return this;
    }

    public JpegSegments Remove(int index)
    {
        Parts.RemoveAt(index);
        return this;
    }

    public JpegSegments Replace(int index, byte[] segment)
    {
        Parts[index] = (segment[1], segment);
        return this;
    }

    public byte[] Build() => [.. Parts.SelectMany(p => p.Bytes)];
}
