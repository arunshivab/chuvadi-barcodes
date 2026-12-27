using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>
/// The result shape decided for 0.1.0 (Rule 5 A-208 (b′), Q-202; brief §5.3): format-neutral
/// facts at the top level, QR facts in <see cref="QrDetails"/>, and <see cref="BarcodeFormats.Default"/>.
/// The symbology identifiers match zxing-cpp's black-box output for the same symbols (U-210).
/// </summary>
public sealed class ResultShapeTests
{
    private static BarcodeResult ReadOne(MatrixSymbol symbol) =>
        BarcodeReader.Read(RasterRenderer.Render(symbol, new RasterRenderOptions { ModuleSize = 4 })).Should().ContainSingle().Subject;

    [Fact]
    public void PlainQrIsQ1()
    {
        BarcodeResult r = ReadOne(QrEncoder.Encode("HELLO 123", new QrEncodeOptions { Version = 2, Mask = 3, ErrorCorrection = QrErrorCorrectionLevel.Q }));
        r.SymbologyIdentifier.Should().Be(new SymbologyIdentifier('Q', '1'));
        r.SymbologyIdentifier.ToString().Should().Be("]Q1");
        r.IsGs1.Should().BeFalse();
        r.Qr.Should().NotBeNull();
        r.Qr!.Version.Should().Be(2);
        r.Qr.Mask.Should().Be(3);
        r.Qr.QrLevel.Should().Be(QrErrorCorrectionLevel.Q);
        r.Qr.MicroQrLevel.Should().BeNull();
        r.Qr.Fnc1.Should().Be(QrFnc1Mode.None);
    }

    [Fact]
    public void Utf8WithEciIsStillQ1BecauseBytesCarryNoEscapes()
    {
        BarcodeResult r = ReadOne(QrEncoder.Encode("héllo €", new QrEncodeOptions { CharacterSet = QrCharacterSet.Utf8 }));
        r.Eci.Should().Be(26);
        r.SymbologyIdentifier.ToString().Should().Be("]Q1");
    }

    [Fact]
    public void Gs1IsQ3()
    {
        BarcodeResult r = ReadOne(QrEncoder.Encode("0109506000134352", new QrEncodeOptions { Fnc1 = QrFnc1Mode.Gs1 }));
        r.SymbologyIdentifier.ToString().Should().Be("]Q3");
        r.IsGs1.Should().BeTrue();
        r.Qr!.Fnc1.Should().Be(QrFnc1Mode.Gs1);
    }

    [Fact]
    public void AimIsQ5()
    {
        BarcodeResult r = ReadOne(QrEncoder.Encode("ABC123", new QrEncodeOptions { Fnc1 = QrFnc1Mode.Aim, AimApplicationIndicator = "37" }));
        r.SymbologyIdentifier.ToString().Should().Be("]Q5");
        r.IsGs1.Should().BeFalse();
        r.Qr!.AimApplicationIndicator.Should().Be("37");
    }

    [Fact]
    public void MicroQrIsQ1WithItsLevel()
    {
        BarcodeResult r = ReadOne(MicroQrEncoder.Encode("12345", new MicroQrEncodeOptions { Version = 2, ErrorCorrection = MicroQrErrorCorrectionLevel.M }));
        r.Format.Should().Be(BarcodeFormat.MicroQrCode);
        r.SymbologyIdentifier.ToString().Should().Be("]Q1");
        r.Qr!.Version.Should().Be(2);
        r.Qr.MicroQrLevel.Should().Be(MicroQrErrorCorrectionLevel.M);
        r.Qr.QrLevel.Should().BeNull();
    }

    [Fact]
    public void QrFactsHaveOnePathOnly()
    {
        typeof(BarcodeResult).GetProperty("Version").Should().BeNull();
        typeof(BarcodeResult).GetProperty("Mask").Should().BeNull();
        typeof(BarcodeResult).GetProperty("CorrectedCodewords").Should().BeNull();
        typeof(QrDetails).GetProperty("Version").Should().NotBeNull();
    }

    [Fact]
    public void DefaultFormatsAreTheQrFamilyAndTheReaderDefault()
    {
        BarcodeFormats.Default.Should().Be(BarcodeFormats.QrCode | BarcodeFormats.MicroQrCode);
        new ReadOptions().Formats.Should().Be(BarcodeFormats.Default);
    }
}
