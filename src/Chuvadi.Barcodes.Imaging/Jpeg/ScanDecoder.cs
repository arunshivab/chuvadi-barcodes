using System;
using System.Threading;

namespace Chuvadi.Barcodes.Imaging.Jpeg;

/// <summary>Decodes the entropy-coded data of one scan.</summary>
/// <remarks>
/// Sequential: F.2.2 (DC difference with prediction, AC run/size with ZRL and EOB).
/// Progressive: G.2 defines the decoder as the reverse of G.1.2's encoder; the four
/// procedures here (DC first, DC refinement, AC first with EOB runs, AC refinement with
/// correction bits for coefficients already non-zero) are derived from G.1.2.1–G.1.2.3.
/// Block order: interleaved scans by MCU (A.2.3); non-interleaved scans in raster order over
/// the component's own block grid (A.2.2). Restart intervals count MCUs and reset predictors
/// and EOB runs (F.2.1.3.1, G.1.2.2); restart markers must appear in sequence.
/// </remarks>
internal sealed class ScanDecoder(JpegDecoder frame, Component[] components, int ss, int se, int ah, int al)
{
    private readonly int[] _scratch = new int[64];
    private readonly short[] _discard = new short[64];
    private int _eobRun;

    public int Run(ReadOnlySpan<byte> file, int start, CancellationToken cancellationToken)
    {
        foreach (Component c in components)
        {
            c.DcPredictor = 0;
        }

        BitReader bits = new(file, start);
        int restart = frame.RestartInterval;
        int expectedMarker = 0;
        int done = 0;
        if (components.Length == 1)
        {
            Component c = components[0];
            int blocksX = BlockCount(frame.Width, c.H, frame.HMax);
            int blocksY = BlockCount(frame.Height, c.V, frame.VMax);
            for (int by = 0; by < blocksY; by++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                for (int bx = 0; bx < blocksX; bx++)
                {
                    HandleRestart(file, ref bits, restart, ref done, ref expectedMarker);
                    DecodeBlock(ref bits, c, bx, by);
                    done++;
                }
            }
        }
        else
        {
            for (int my = 0; my < frame.McusY; my++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!frame.Progressive)
                {
                    frame.BeginMcuRow(my);
                }

                for (int mx = 0; mx < frame.McusX; mx++)
                {
                    HandleRestart(file, ref bits, restart, ref done, ref expectedMarker);
                    foreach (Component c in components)
                    {
                        for (int v = 0; v < c.V; v++)
                        {
                            for (int h = 0; h < c.H; h++)
                            {
                                DecodeBlock(ref bits, c, (mx * c.H) + h, (my * c.V) + v);
                            }
                        }
                    }

                    done++;
                }

                if (!frame.Progressive)
                {
                    frame.EndMcuRow(my);
                }
            }
        }

        return EndOfScan(file, bits.Position);
    }

    private static int BlockCount(int size, int factor, int max) => ((((size * factor) + max - 1) / max) + 7) / 8;

    /// <summary>Finds the marker that ends the scan, skipping bytes the encoder left before it.</summary>
    private static int EndOfScan(ReadOnlySpan<byte> file, int at)
    {
        while (at + 1 < file.Length)
        {
            if (file[at] == 0xFF && file[at + 1] != 0x00 && file[at + 1] != 0xFF && (file[at + 1] < 0xD0 || file[at + 1] > 0xD7))
            {
                return at;
            }

            at++;
        }

        throw ImageDecodingException.At(ImageDecodingFailure.Truncated, at, "File ends inside entropy-coded data.");
    }

    private void HandleRestart(ReadOnlySpan<byte> file, ref BitReader bits, int interval, ref int done, ref int expected)
    {
        if (interval == 0 || done == 0 || done % interval != 0)
        {
            return;
        }

        int at = bits.AlignToMarker();
        while (at + 1 < file.Length && file[at] == 0xFF && file[at + 1] == 0xFF)
        {
            at++;
        }

        if (at + 1 >= file.Length)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.Truncated, at, "File ends before a restart marker.");
        }

        if (file[at] != 0xFF || file[at + 1] != 0xD0 + expected)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.CorruptCompressedData, at, $"Expected restart marker RST{expected}.");
        }

        bits.Restart(at + 2);
        expected = (expected + 1) & 7;
        _eobRun = 0;
        foreach (Component c in components)
        {
            c.DcPredictor = 0;
        }
    }

    private void DecodeBlock(ref BitReader bits, Component c, int bx, int by)
    {
        if (!frame.Progressive)
        {
            DecodeSequential(ref bits, c, bx, by);
            return;
        }

        Span<short> block = c.Stored ? c.Coefficients.AsSpan(((by * c.BlocksPerLine) + bx) * 64, 64) : _discard;
        if (ss == 0)
        {
            if (ah == 0)
            {
                int t = frame.Dc(c.DcTable, bits.Position).Decode(ref bits);
                if (t > 11)
                {
                    throw ImageDecodingException.At(ImageDecodingFailure.CorruptCompressedData, bits.Position, "DC size over 11.");
                }

                c.DcPredictor += bits.ReceiveExtend(t);
                block[0] = (short)(c.DcPredictor << al);
            }
            else if (bits.ReadBits(1) == 1)
            {
                block[0] |= (short)(1 << al);
            }

            return;
        }

        if (ah == 0)
        {
            AcFirst(ref bits, c, block);
        }
        else
        {
            AcRefine(ref bits, c, block);
        }
    }

    private void DecodeSequential(ref BitReader bits, Component c, int bx, int by)
    {
        Span<int> zz = _scratch;
        zz.Clear();
        int t = frame.Dc(c.DcTable, bits.Position).Decode(ref bits);
        if (t > 11)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.CorruptCompressedData, bits.Position, "DC size over 11.");
        }

        c.DcPredictor += bits.ReceiveExtend(t);
        zz[0] = c.DcPredictor;
        HuffmanTable ac = frame.Ac(c.AcTable, bits.Position);
        for (int k = 1; k < 64;)
        {
            int rs = ac.Decode(ref bits);
            int r = rs >> 4;
            int s = rs & 15;
            if (s == 0)
            {
                if (r != 15)
                {
                    break;
                }

                k += 16;
                continue;
            }

            k += r;
            if (k > 63)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.CorruptCompressedData, bits.Position, "AC run past the end of the block.");
            }

            zz[k] = bits.ReceiveExtend(s);
            k++;
        }

        if (!c.Stored)
        {
            return;
        }

        int[] q = frame.Quant(c.Tq);
        Span<int> natural = stackalloc int[64];
        for (int k = 0; k < 64; k++)
        {
            natural[Idct.ZigZag[k]] = zz[k] * q[k];
        }

        int stride = c.BlocksPerLine * 8;
        Idct.Transform(natural, c.Plane.AsSpan(((by - c.PlaneBlockRow) * 8 * stride) + (bx * 8)), stride);
    }

    private void AcFirst(ref BitReader bits, Component c, Span<short> block)
    {
        if (_eobRun > 0)
        {
            _eobRun--;
            return;
        }

        HuffmanTable ac = frame.Ac(c.AcTable, bits.Position);
        for (int k = ss; k <= se; k++)
        {
            int rs = ac.Decode(ref bits);
            int r = rs >> 4;
            int s = rs & 15;
            if (s == 0)
            {
                if (r < 15)
                {
                    _eobRun = (1 << r) + bits.ReadBits(r) - 1;
                    return;
                }

                k += 15;
                continue;
            }

            k += r;
            if (k > se)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.CorruptCompressedData, bits.Position, "AC run past the end of the band.");
            }

            block[k] = (short)(bits.ReceiveExtend(s) << al);
        }
    }

    private void AcRefine(ref BitReader bits, Component c, Span<short> block)
    {
        int plus = 1 << al;
        int minus = -1 << al;
        int k = ss;
        if (_eobRun == 0)
        {
            HuffmanTable ac = frame.Ac(c.AcTable, bits.Position);
            for (; k <= se; k++)
            {
                int rs = ac.Decode(ref bits);
                int r = rs >> 4;
                int s = rs & 15;
                int value = 0;
                if (s == 0)
                {
                    if (r < 15)
                    {
                        _eobRun = (1 << r) + bits.ReadBits(r);
                        break;
                    }
                }
                else
                {
                    if (s != 1)
                    {
                        throw ImageDecodingException.At(ImageDecodingFailure.CorruptCompressedData, bits.Position, "Refinement size must be 1.");
                    }

                    value = bits.ReadBits(1) == 1 ? plus : minus;
                }

                while (k <= se)
                {
                    if (block[k] != 0)
                    {
                        Refine(ref bits, ref block[k], plus, minus);
                    }
                    else
                    {
                        if (r == 0)
                        {
                            if (value != 0)
                            {
                                block[k] = (short)value;
                            }

                            break;
                        }

                        r--;
                    }

                    k++;
                }
            }
        }

        if (_eobRun > 0)
        {
            for (; k <= se; k++)
            {
                if (block[k] != 0)
                {
                    Refine(ref bits, ref block[k], plus, minus);
                }
            }

            _eobRun--;
        }
    }

    private static void Refine(ref BitReader bits, ref short coefficient, int plus, int minus)
    {
        if (bits.ReadBits(1) == 1 && (coefficient & plus) == 0)
        {
            coefficient += (short)(coefficient >= 0 ? plus : minus);
        }
    }
}
