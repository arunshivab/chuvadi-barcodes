using System;
using System.Collections.Generic;
using System.Threading;

namespace Chuvadi.Barcodes.Imaging.Jpeg;

/// <summary>Decodes JPEG files: baseline, extended sequential (8-bit, Huffman) and progressive (Huffman).</summary>
/// <remarks>
/// Syntax: ITU-T T.81 Annex B (markers, frame and scan headers, DQT, DHT, DRI, DNL, APPn,
/// COM). Sequential decoding: F.2. Progressive decoding: G.2, which defines the decoder as the
/// reverse of the encoder procedures of G.1.2 (spectral selection with EOB runs, successive
/// approximation with correction bits); the decoding steps here are derived from that text.
/// MCU and block order: A.2. Colour: ITU-T T.871 clause 7 (YCbCr → RGB); four-component and
/// Adobe APP14 handling per Rule 5 B-65/B-69 (U-17). Unsupported processes (12-bit,
/// arithmetic, lossless, hierarchical) are rejected (D-431 Q-9). Strict: data ending early,
/// trailing data, bad tables and out-of-order markers are errors.
/// </remarks>
internal sealed class JpegDecoder
{
    private readonly HuffmanTable?[] _dcTables = new HuffmanTable?[4];
    private readonly HuffmanTable?[] _acTables = new HuffmanTable?[4];
    private readonly int[]?[] _quant = new int[]?[4];
    private readonly List<Component> _components = [];
    private int _restartInterval;
    private int _adobeTransform = -1;
    private bool _progressive;
    private int _hMax = 1;
    private int _vMax = 1;
    private int _mcusX;
    private int _mcusY;
    private int _frameOffset = -1;
    private bool _allocated;
    private OutputMode _mode;
    private PixelSink? _sink;
    private bool _luminanceOnly;

    public int Width { get; private set; }

    /// <summary>Gets the offset just after the EOI marker when bytes follow it (Rule 5 T5-16), or -1.</summary>
    public int TrailingDataStart { get; private set; } = -1;

    public int Height { get; private set; }

    public int ComponentCount => _components.Count;

    public int ExifOrientation { get; private set; } = 1;

    public ExifStatus ExifStatus { get; private set; }

    public static bool HasSignature(ReadOnlySpan<byte> file) => file.Length >= 3 && file[0] == 0xFF && file[1] == 0xD8 && file[2] == 0xFF;

    /// <summary>Reads markers up to and including the frame header (and EXIF), for <c>ReadInfo</c>.</summary>
    public static JpegDecoder ReadHeader(ReadOnlySpan<byte> file, ReadLimits limits)
    {
        JpegDecoder jpeg = new();
        int at = 2;
        int scanLimit = Math.Min(file.Length, 1 << 20);
        while (at < scanLimit)
        {
            (int marker, int segmentStart) = NextMarker(file, at);
            if (marker == 0xD9 || marker == 0xDA)
            {
                break;
            }

            int length = SegmentLength(file, segmentStart);
            ReadOnlySpan<byte> data = file.Slice(segmentStart + 2, length - 2);
            if (IsFrame(marker))
            {
                jpeg.ReadFrame(marker, data, segmentStart, limits, sizeCheck: false);
                return jpeg;
            }

            if (marker == 0xE1)
            {
                jpeg.ReadApp1(data);
            }

            at = segmentStart + length;
        }

        throw ImageDecodingException.At(ImageDecodingFailure.Truncated, at, "No frame header in the first megabyte.");
    }

    /// <summary>Decodes the whole file.</summary>
    public static (JpegDecoder Decoder, JpegResult Result) Decode(ReadOnlySpan<byte> file, bool luminanceOnly, ReadLimits limits, CancellationToken cancellationToken)
    {
        JpegDecoder jpeg = new();
        int at = 2;
        bool frameSeen = false;
        bool scanSeen = false;
        int markers = 0;
        while (true)
        {
            if (++markers > file.Length)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "Too many markers.");
            }

            cancellationToken.ThrowIfCancellationRequested();
            (int marker, int segmentStart) = NextMarker(file, at);
            if (marker == 0xD9)
            {
                if (!scanSeen)
                {
                    throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, segmentStart, "EOI before any scan.");
                }

                // Rule 5 T5-16: data after EOI (phones append a preview JPEG and vendor blocks) is not
                // decoded; the reader reports it as a warning instead of rejecting the file.
                jpeg.TrailingDataStart = segmentStart < file.Length ? segmentStart : -1;
                break;
            }

            if (marker == 0xD8 || (marker >= 0xD0 && marker <= 0xD7) || marker == 0x01)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, segmentStart, $"Unexpected marker FF{marker:X2}.");
            }

            int length = SegmentLength(file, segmentStart);
            ReadOnlySpan<byte> data = file.Slice(segmentStart + 2, length - 2);
            int next = segmentStart + length;
            switch (marker)
            {
                case 0xC0:
                case 0xC1:
                case 0xC2:
                    if (frameSeen)
                    {
                        throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, segmentStart, "Second frame header.");
                    }

                    jpeg.ReadFrame(marker, data, segmentStart, limits, sizeCheck: true);
                    frameSeen = true;
                    break;
                case 0xC3 or 0xC5 or 0xC6 or 0xC7 or 0xC9 or 0xCA or 0xCB or 0xCD or 0xCE or 0xCF or 0xCC or 0xDE or 0xDF:
                    throw ImageDecodingException.At(ImageDecodingFailure.UnsupportedFeature, segmentStart, $"JPEG process with marker FF{marker:X2} (lossless, hierarchical or arithmetic) is not supported.");
                case 0xC4:
                    jpeg.ReadHuffman(data, segmentStart);
                    break;
                case 0xDB:
                    jpeg.ReadQuantisation(data, segmentStart);
                    break;
                case 0xDD:
                    if (data.Length != 2)
                    {
                        throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, segmentStart, "DRI length must be 4.");
                    }

                    jpeg._restartInterval = (data[0] << 8) | data[1];
                    break;
                case 0xDC:
                    if (!scanSeen || data.Length != 2)
                    {
                        throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, segmentStart, "DNL out of place.");
                    }

                    break;
                case 0xDA:
                    if (!frameSeen)
                    {
                        throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, segmentStart, "Scan before frame header.");
                    }

                    if (jpeg.Height == 0)
                    {
                        jpeg.ResolveDnl(file, next, limits);
                    }

                    if (!jpeg._allocated)
                    {
                        jpeg.RequirePlausibleScan(file, data, segmentStart, next);
                    }

                    jpeg.AllocateOnce(luminanceOnly, limits, data.Length > 0 ? data[0] : 0);
                    next = jpeg.ReadScan(file, data, segmentStart, next, luminanceOnly, cancellationToken);
                    scanSeen = true;
                    break;
                case 0xE1:
                    jpeg.ReadApp1(data);
                    break;
                case 0xEE:
                    jpeg.ReadAdobe(data);
                    break;
                default:
                    if (!((marker >= 0xE0 && marker <= 0xEF) || marker == 0xFE))
                    {
                        throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, segmentStart, $"Unknown marker FF{marker:X2}.");
                    }

                    break;
            }

            at = next;
        }

        return (jpeg, jpeg.Finish(cancellationToken));
    }

    private static bool IsFrame(int marker) => marker >= 0xC0 && marker <= 0xCF && marker != 0xC4 && marker != 0xC8 && marker != 0xCC;

    /// <summary>Finds the marker at <paramref name="at"/>, skipping fill bytes (B.1.1.2).</summary>
    private static (int Marker, int Start) NextMarker(ReadOnlySpan<byte> file, int at)
    {
        if (at >= file.Length)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.Truncated, at, "File ends before EOI.");
        }

        if (file[at] != 0xFF)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, at, "Expected a marker.");
        }

        while (at + 1 < file.Length && file[at + 1] == 0xFF)
        {
            at++;
        }

        if (at + 1 >= file.Length)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.Truncated, at, "File ends inside a marker.");
        }

        return (file[at + 1], at + 2);
    }

    private static int SegmentLength(ReadOnlySpan<byte> file, int start)
    {
        if (start + 2 > file.Length)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.Truncated, start, "Segment length cut short.");
        }

        int length = (file[start] << 8) | file[start + 1];
        if (length < 2 || start + length > file.Length)
        {
            throw ImageDecodingException.At(length < 2 ? ImageDecodingFailure.BadStructure : ImageDecodingFailure.Truncated, start, "Segment length invalid.");
        }

        return length;
    }

    private void ReadFrame(int marker, ReadOnlySpan<byte> data, int offset, ReadLimits limits, bool sizeCheck)
    {
        if (data.Length < 6)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, offset, "Frame header too short.");
        }

        if (data[0] != 8)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.UnsupportedFeature, offset, $"{data[0]}-bit samples are not supported (8-bit only).");
        }

        _progressive = marker == 0xC2;
        _frameOffset = offset;
        Height = (data[1] << 8) | data[2];
        Width = (data[3] << 8) | data[4];
        int count = data[5];
        if (Width == 0 || count < 1 || count > 4 || data.Length != 6 + (3 * count))
        {
            throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, offset, "Frame header fields invalid.");
        }

        for (int i = 0; i < count; i++)
        {
            int id = data[6 + (3 * i)];
            int h = data[7 + (3 * i)] >> 4;
            int v = data[7 + (3 * i)] & 15;
            int tq = data[8 + (3 * i)];
            if (h < 1 || h > 4 || v < 1 || v > 4 || tq > 3 || _components.Exists(c => c.Id == id))
            {
                throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, offset, "Component fields invalid.");
            }

            _components.Add(new Component(id, h, v, tq));
            _hMax = Math.Max(_hMax, h);
            _vMax = Math.Max(_vMax, v);
        }

        if (sizeCheck && Height > 0)
        {
            limits.RequireSize(Width, Height);
        }
    }

    private void ReadQuantisation(ReadOnlySpan<byte> data, int offset)
    {
        // T.81 B.2.4.1 says Pq shall be 0 with 8-bit samples, but common encoders write 16-bit
        // tables at very low quality settings; they are accepted (Rule 5 line T2-2).
        int at = 0;
        while (at < data.Length)
        {
            int pq = data[at] >> 4;
            int tq = data[at] & 15;
            int size = pq == 0 ? 64 : 128;
            if (pq > 1 || tq > 3 || at + 1 + size > data.Length)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, offset, "DQT precision, destination or length invalid.");
            }

            int[] table = new int[64];
            for (int k = 0; k < 64; k++)
            {
                table[k] = pq == 0 ? data[at + 1 + k] : (data[at + 1 + (2 * k)] << 8) | data[at + 2 + (2 * k)];
                if (table[k] == 0)
                {
                    throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, offset, "DQT entry 0 (B.2.4.1 requires 1 or more).");
                }
            }

            _quant[tq] = table;
            at += 1 + size;
        }
    }

    private void ReadHuffman(ReadOnlySpan<byte> data, int offset)
    {
        int at = 0;
        while (at < data.Length)
        {
            if (at + 17 > data.Length)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.BadHuffmanTable, offset, "DHT cut short.");
            }

            int tc = data[at] >> 4;
            int th = data[at] & 15;
            if (tc > 1 || th > 3)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.BadHuffmanTable, offset, "DHT class or destination invalid.");
            }

            ReadOnlySpan<byte> counts = data.Slice(at + 1, 16);
            int total = 0;
            foreach (byte c in counts)
            {
                total += c;
            }

            if (total > 256 || at + 17 + total > data.Length)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.BadHuffmanTable, offset, "DHT value count invalid.");
            }

            HuffmanTable table = new(counts, data.Slice(at + 17, total), offset);
            if (tc == 0)
            {
                _dcTables[th] = table;
            }
            else
            {
                _acTables[th] = table;
            }

            at += 17 + total;
        }
    }

    private void ReadApp1(ReadOnlySpan<byte> data)
    {
        if (data.Length >= 6 && data[..6].SequenceEqual("Exif\0\0"u8))
        {
            (ExifOrientation, ExifStatus) = ExifReader.ReadOrientation(data[6..]);
        }
    }

    private void ReadAdobe(ReadOnlySpan<byte> data)
    {
        // "Adobe", version (2), flags0 (2), flags1 (2), transform (1): layout inferred from
        // files written by ImageMagick and checked against djpeg/Pillow output (TRACE U-17).
        if (data.Length >= 12 && data[..5].SequenceEqual("Adobe"u8))
        {
            _adobeTransform = data[11];
        }
    }

    private void ResolveDnl(ReadOnlySpan<byte> file, int scanDataStart, ReadLimits limits)
    {
        // Height 0 in the frame header: the height arrives in a DNL marker after the first scan (B.2.5).
        if (_progressive)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.UnsupportedFeature, _frameOffset, "DNL with progressive frames is not supported.");
        }

        int at = scanDataStart;
        while (at + 1 < file.Length)
        {
            if (file[at] == 0xFF && file[at + 1] != 0x00 && file[at + 1] != 0xFF && (file[at + 1] < 0xD0 || file[at + 1] > 0xD7))
            {
                if (file[at + 1] == 0xDC && at + 6 <= file.Length)
                {
                    Height = (file[at + 4] << 8) | file[at + 5];
                    if (Height == 0)
                    {
                        break;
                    }

                    limits.RequireSize(Width, Height);
                    return;
                }

                break;
            }

            at++;
        }

        throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, _frameOffset, "Height 0 without a DNL marker after the first scan.");
    }

    /// <summary>
    /// Chooses how output is produced and checks the memory plan (L-11) before allocating:
    /// <see cref="OutputMode.ZeroCopy"/> when the result is the first component's own plane
    /// (grey, 2-component, or luminance of YCbCr at full resolution); <see cref="OutputMode.Rows"/>
    /// when pixels can be produced one MCU row at a time (sequential with every component in the
    /// first scan, or any progressive file once its coefficients are complete); otherwise
    /// <see cref="OutputMode.FullPlanes"/> (sequential files with several scans).
    /// </summary>
    /// <summary>
    /// Rejects, before any plane is allocated, a first scan whose entropy-coded data is too short
    /// for the blocks it must cover (Rule 5 line T4-A1, owner review A1-1). A sequential block
    /// costs at least 2 bits (a DC code and an EOB, each at least 1 bit); a progressive DC scan
    /// at least 1 bit per block (its DC code). Counting every byte up to the next marker
    /// (restart markers included) over-estimates the data, so no valid file is refused.
    /// </summary>
    private void RequirePlausibleScan(ReadOnlySpan<byte> file, ReadOnlySpan<byte> header, int offset, int dataStart)
    {
        int ns = header.Length > 0 ? header[0] : 0;
        if (ns < 1 || ns > 4 || header.Length != 4 + (2 * ns))
        {
            return; // ReadScan reports the bad header.
        }

        long mcusX = (Width + (8L * _hMax) - 1) / (8L * _hMax);
        long mcusY = (Height + (8L * _vMax) - 1) / (8L * _vMax);
        long blocks = 0;
        for (int i = 0; i < ns; i++)
        {
            int id = header[1 + (2 * i)];
            Component? c = _components.Find(x => x.Id == id);
            if (c is null)
            {
                return;
            }

            if (ns == 1)
            {
                long columns = ((((long)Width * c.H) + _hMax - 1) / _hMax + 7) / 8;
                long rows = ((((long)Height * c.V) + _vMax - 1) / _vMax + 7) / 8;
                blocks += columns * rows;
            }
            else
            {
                blocks += mcusX * mcusY * c.H * c.V;
            }
        }

        int ss = header[1 + (2 * ns)];
        long bitsPerBlock = !_progressive ? 2 : ss == 0 ? 1 : 0;
        long available = 8L * (SkipEntropyData(file, dataStart) - dataStart);
        if (available < bitsPerBlock * blocks)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.Truncated, offset, $"The first scan's {available / 8} bytes can't code its {blocks} blocks.");
        }
    }

    private void AllocateOnce(bool luminanceOnly, ReadLimits limits, int firstScanComponents)
    {
        if (_allocated)
        {
            return;
        }

        _allocated = true;
        _luminanceOnly = luminanceOnly;
        _mcusX = (Width + (8 * _hMax) - 1) / (8 * _hMax);
        _mcusY = (Height + (8 * _vMax) - 1) / (8 * _vMax);
        bool firstPlaneOnly = _components.Count <= 2 || (luminanceOnly && JpegColour.LumaIsFirstPlane(_components.Count, _adobeTransform, _components));
        Component first = _components[0];
        if (firstPlaneOnly && first.H == _hMax && first.V == _vMax)
        {
            _mode = OutputMode.ZeroCopy;
        }
        else if (_progressive || firstScanComponents == _components.Count)
        {
            _mode = OutputMode.Rows;
        }
        else
        {
            _mode = OutputMode.FullPlanes;
        }

        long planned = _mode == OutputMode.ZeroCopy ? 0 : PixelSink.PlannedBytes(Width, Height, luminanceOnly ? null : OutputFormat());
        for (int i = 0; i < _components.Count; i++)
        {
            Component c = _components[i];
            c.BlocksPerLine = _mcusX * c.H;
            c.BlocksPerColumn = _mcusY * c.V;
            c.Stored = i == 0 || !firstPlaneOnly;
            if (c.Stored)
            {
                long full = (long)c.BlocksPerLine * c.BlocksPerColumn * 64;
                long rows = _mode == OutputMode.Rows ? (long)c.BlocksPerLine * c.V * 64 : full;
                planned += rows + (_progressive ? 2 * full : 0);
            }
        }

        limits.RequireWorkingBytes(planned);
        if (_mode != OutputMode.ZeroCopy)
        {
            _sink = luminanceOnly ? PixelSink.ForLuminance(Width, Height) : PixelSink.ForPixels(Width, Height, OutputFormat());
        }

        foreach (Component c in _components)
        {
            if (!c.Stored)
            {
                continue;
            }

            int blockRows = _mode == OutputMode.Rows ? c.V : c.BlocksPerColumn;
            c.Plane = new byte[c.BlocksPerLine * blockRows * 64];
            if (_progressive)
            {
                c.Coefficients = new short[c.BlocksPerLine * c.BlocksPerColumn * 64];
            }
        }
    }

    /// <summary>Called by a sequential interleaved scan before MCU row <paramref name="mcuRow"/>.</summary>
    internal void BeginMcuRow(int mcuRow)
    {
        if (_mode != OutputMode.Rows)
        {
            return;
        }

        foreach (Component c in _components)
        {
            c.PlaneBlockRow = mcuRow * c.V;
        }
    }

    /// <summary>Called by a sequential interleaved scan after MCU row <paramref name="mcuRow"/>.</summary>
    internal void EndMcuRow(int mcuRow)
    {
        if (_mode == OutputMode.Rows)
        {
            EmitRows(mcuRow);
        }
    }

    private void EmitRows(int mcuRow)
    {
        int start = mcuRow * 8 * _vMax;
        JpegColour.ConvertRows(this, _components, _luminanceOnly, _sink!, start, Math.Min(Height, start + (8 * _vMax)));
    }

    private PixelFormat OutputFormat() => _components.Count <= 2 ? PixelFormat.Gray8 : PixelFormat.Rgb24;

    private int ReadScan(ReadOnlySpan<byte> file, ReadOnlySpan<byte> header, int offset, int dataStart, bool luminanceOnly, CancellationToken cancellationToken)
    {
        int ns = header.Length > 0 ? header[0] : 0;
        if (ns < 1 || ns > 4 || header.Length != 4 + (2 * ns))
        {
            throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, offset, "Scan header invalid.");
        }

        Component[] scan = new Component[ns];
        int blocksPerMcu = 0;
        for (int i = 0; i < ns; i++)
        {
            int id = header[1 + (2 * i)];
            Component c = _components.Find(x => x.Id == id)
                ?? throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, offset, $"Scan names unknown component {id}.");
            c.DcTable = header[2 + (2 * i)] >> 4;
            c.AcTable = header[2 + (2 * i)] & 15;
            if (c.DcTable > 3 || c.AcTable > 3)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, offset, "Scan table selector invalid.");
            }

            if (!_progressive && c.ScanCount > 0)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, offset, $"Component {id} appears in two sequential scans.");
            }

            if (Array.IndexOf(scan, c) >= 0)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, offset, $"Component {id} named twice in one scan.");
            }

            c.ScanCount++;
            scan[i] = c;
            blocksPerMcu += c.H * c.V;
        }

        int ss = header[1 + (2 * ns)];
        int se = header[2 + (2 * ns)];
        int ah = header[3 + (2 * ns)] >> 4;
        int al = header[3 + (2 * ns)] & 15;
        ValidateScanParameters(ns, ss, se, ah, al, blocksPerMcu, offset);

        // Luminance-only reads skip scans that hold no needed component and no DC for it.
        bool needed = !luminanceOnly || Array.Exists(scan, c => c.Stored);
        if (!needed)
        {
            return SkipEntropyData(file, dataStart);
        }

        ScanDecoder decoder = new(this, scan, ss, se, ah, al);
        return decoder.Run(file, dataStart, cancellationToken);
    }

    private void ValidateScanParameters(int ns, int ss, int se, int ah, int al, int blocksPerMcu, int offset)
    {
        bool ok;
        if (!_progressive)
        {
            ok = ss == 0 && se == 63 && ah == 0 && al == 0;
        }
        else if (ss == 0)
        {
            ok = se == 0 && al <= 13 && ah <= 13;
        }
        else
        {
            ok = ns == 1 && se >= ss && se <= 63 && al <= 13 && ah <= 13;
        }

        if (!ok || (ns > 1 && blocksPerMcu > 10))
        {
            throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, offset, "Scan parameters invalid for this process.");
        }
    }

    /// <summary>Skips a scan's entropy-coded data; returns the offset of the marker that ends it.</summary>
    private static int SkipEntropyData(ReadOnlySpan<byte> file, int at)
    {
        while (at + 1 < file.Length)
        {
            if (file[at] == 0xFF && file[at + 1] != 0x00 && (file[at + 1] < 0xD0 || file[at + 1] > 0xD7))
            {
                return at;
            }

            at++;
        }

        throw ImageDecodingException.At(ImageDecodingFailure.Truncated, at, "File ends inside entropy-coded data.");
    }

    private JpegResult Finish(CancellationToken cancellationToken)
    {
        if (!_allocated)
        {
            throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, -1, "No scan.");
        }

        foreach (Component c in _components)
        {
            if (c.Stored && c.ScanCount == 0)
            {
                throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, -1, $"Component {c.Id} never appears in a scan.");
            }
        }

        if (_progressive)
        {
            if (_mode == OutputMode.Rows)
            {
                for (int my = 0; my < _mcusY; my++)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    foreach (Component c in _components)
                    {
                        if (c.Stored)
                        {
                            c.PlaneBlockRow = my * c.V;
                            TransformBlockRows(c, my * c.V, (my + 1) * c.V);
                        }
                    }

                    EmitRows(my);
                }
            }
            else
            {
                foreach (Component c in _components)
                {
                    if (c.Stored)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        TransformBlockRows(c, 0, c.BlocksPerColumn);
                    }
                }
            }
        }

        if (_mode == OutputMode.ZeroCopy)
        {
            Component c = _components[0];
            return new JpegResult(c.Plane, c.BlocksPerLine * 8, _luminanceOnly ? null : PixelFormat.Gray8, Width, Height);
        }

        if (_mode == OutputMode.FullPlanes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            JpegColour.ConvertRows(this, _components, _luminanceOnly, _sink!, 0, Height);
        }

        return new JpegResult(_sink!);
    }

    private void TransformBlockRows(Component c, int fromBlockRow, int toBlockRow)
    {
        int[] q = Quant(c.Tq);
        Span<int> natural = stackalloc int[64];
        int stride = c.BlocksPerLine * 8;
        for (int by = fromBlockRow; by < toBlockRow; by++)
        {
            int planeRow = by - c.PlaneBlockRow;
            for (int bx = 0; bx < c.BlocksPerLine; bx++)
            {
                int block = ((by * c.BlocksPerLine) + bx) * 64;
                for (int k = 0; k < 64; k++)
                {
                    natural[Idct.ZigZag[k]] = c.Coefficients![block + k] * q[k];
                }

                Idct.Transform(natural, c.Plane.AsSpan((planeRow * 8 * stride) + (bx * 8)), stride);
            }
        }
    }

    internal int HMax => _hMax;

    internal int VMax => _vMax;

    internal int McusX => _mcusX;

    internal int McusY => _mcusY;

    internal int RestartInterval => _restartInterval;

    internal bool Progressive => _progressive;

    internal int AdobeTransform => _adobeTransform;

    internal HuffmanTable Dc(int index, int offset) => _dcTables[index] ?? throw ImageDecodingException.At(ImageDecodingFailure.BadHuffmanTable, offset, "Scan uses an undefined DC table.");

    internal HuffmanTable Ac(int index, int offset) => _acTables[index] ?? throw ImageDecodingException.At(ImageDecodingFailure.BadHuffmanTable, offset, "Scan uses an undefined AC table.");

    internal int[] Quant(int index) => _quant[index] ?? throw ImageDecodingException.At(ImageDecodingFailure.BadStructure, -1, "Missing quantisation table.");
}

/// <summary>One frame component and its storage.</summary>
internal sealed class Component(int id, int h, int v, int tq)
{
    public int Id { get; } = id;

    public int H { get; } = h;

    public int V { get; } = v;

    public int Tq { get; } = tq;

    public int DcTable { get; set; }

    public int AcTable { get; set; }

    public int BlocksPerLine { get; set; }

    public int BlocksPerColumn { get; set; }

    public bool Stored { get; set; }

    public byte[] Plane { get; set; } = [];

    public short[]? Coefficients { get; set; }

    public int DcPredictor { get; set; }

    /// <summary>Gets or sets the block row held in plane row 0 (non-zero only when planes hold one MCU row).</summary>
    public int PlaneBlockRow { get; set; }

    public int ScanCount { get; set; }

    private int[]? _columnMap;

    /// <summary>Gets the plane column of each image column (box upsampling), built once.</summary>
    public int[] ColumnMap(int width, int hMax)
    {
        if (_columnMap is null)
        {
            _columnMap = new int[width];
            for (int x = 0; x < width; x++)
            {
                _columnMap[x] = x * H / hMax;
            }
        }

        return _columnMap;
    }
}

/// <summary>How a decode produces its output.</summary>
internal enum OutputMode
{
    ZeroCopy,
    Rows,
    FullPlanes,
}

/// <summary>A decode's output: either a finished sink or the first component's plane used as is.</summary>
internal sealed class JpegResult
{
    private readonly PixelSink? _sink;
    private readonly byte[]? _plane;
    private readonly int _stride;
    private readonly PixelFormat? _format;
    private readonly int _width;
    private readonly int _height;

    public JpegResult(PixelSink sink)
    {
        _sink = sink;
    }

    public JpegResult(byte[] plane, int stride, PixelFormat? format, int width, int height)
    {
        _plane = plane;
        _stride = stride;
        _format = format;
        _width = width;
        _height = height;
    }

    public PixelBuffer ToPixelBuffer() => _sink is not null
        ? _sink.ToPixelBuffer()
        : PixelBuffer.FromOwned(_plane!, _width, _height, _stride, _format ?? throw new InvalidOperationException("Luminance result."));

    public LuminanceImage ToLuminance() => _sink is not null
        ? _sink.ToLuminance()
        : LuminanceImage.FromOwnedBuffer(_plane!, _width, _height, _stride);
}
