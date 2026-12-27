using System;
using System.Collections.Generic;

namespace Chuvadi.Barcodes.Decoders;

/// <summary>
/// One symbol read from an image. The top level holds facts every symbology has; what is
/// particular to a family is in its details object, such as <see cref="Qr"/> (Rule 5 A-208 (b′)).
/// </summary>
public sealed class BarcodeResult
{
    private readonly byte[] _bytes;

    internal BarcodeResult(SymbolContent content, BarcodeFormat format, IReadOnlyList<ImagePoint> corners, bool mirrored, bool inverted)
    {
        Format = format;
        _bytes = content.Bytes;
        Text = content.Text;
        TextError = content.TextError;
        TextSource = content.TextSource;
        Eci = content.FirstEci >= 0 ? content.FirstEci : null;
        StructuredAppend = content.StructuredAppend;
        IsGs1 = content.Fnc1 == QrFnc1Mode.Gs1;
        SymbologyIdentifier = new SymbologyIdentifier('Q', content.Fnc1 switch
        {
            QrFnc1Mode.Gs1 => '3',
            QrFnc1Mode.Aim => '5',
            _ => '1',
        });
        Corners = corners;
        Mirrored = mirrored;
        Inverted = inverted;
        Qr = new QrDetails(content);
    }

    /// <summary>Gets the symbology.</summary>
    public BarcodeFormat Format { get; }

    /// <summary>Gets the payload bytes exactly as decoded, without ECI escape sequences (for QR, the segments' bytes in order: see <see cref="DecodedSegment.Bytes"/>).</summary>
    public ReadOnlyMemory<byte> Bytes => _bytes;

    /// <summary>Gets the text, decoded strictly; null when <see cref="TextError"/> says why. Never contains a substituted U+FFFD.</summary>
    public string? Text { get; }

    /// <summary>Gets why <see cref="Text"/> is null, or null when it isn't.</summary>
    public TextDecodingFailure? TextError { get; }

    /// <summary>Gets where the text interpretation came from.</summary>
    public TextSource TextSource { get; }

    /// <summary>Gets the symbology identifier for the data as returned ("]Q1", "]Q3" or "]Q5" for the QR family; see <see cref="Chuvadi.Barcodes.SymbologyIdentifier"/>).</summary>
    public SymbologyIdentifier SymbologyIdentifier { get; }

    /// <summary>Gets whether the symbol marks its data as GS1 element strings (FNC1 in first position).</summary>
    public bool IsGs1 { get; }

    /// <summary>Gets the first ECI in the symbol, or null.</summary>
    public int? Eci { get; }

    /// <summary>Gets the structured-append header, or null.</summary>
    public QrStructuredAppendInfo? StructuredAppend { get; }

    /// <summary>Gets the four corners of the symbol (without quiet zone) in input pixels, clockwise from the corner at the top-left finder pattern as stored.</summary>
    public IReadOnlyList<ImagePoint> Corners { get; }

    /// <summary>Gets whether the symbol was read mirrored.</summary>
    public bool Mirrored { get; }

    /// <summary>Gets whether the symbol was read light-on-dark.</summary>
    public bool Inverted { get; }

    /// <summary>Gets the QR Code and Micro QR Code details; null for other symbologies.</summary>
    public QrDetails? Qr { get; }
}
