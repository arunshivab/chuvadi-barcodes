using System;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>Owner T3 review A1-2 and A1-3: one "none" convention (null) and validated public records.</summary>
public sealed class PublicShapeTests
{
    [Theory]
    [InlineData(TextDecodingFailureReason.InvalidBytes, 0, null, true)]
    [InlineData(TextDecodingFailureReason.InvalidBytes, 17, 26, true)]
    [InlineData(TextDecodingFailureReason.InvalidBytes, null, 26, false)]
    [InlineData(TextDecodingFailureReason.InvalidBytes, -1, null, false)]
    [InlineData(TextDecodingFailureReason.UnsupportedEci, null, 25, true)]
    [InlineData(TextDecodingFailureReason.UnsupportedEci, 3, 25, false)]
    [InlineData(TextDecodingFailureReason.BinaryData, null, 899, true)]
    [InlineData(TextDecodingFailureReason.BinaryData, null, -1, false)]
    [InlineData(TextDecodingFailureReason.BinaryData, null, 1000000, false)]
    [InlineData((TextDecodingFailureReason)9, null, null, false)]
    public void TextDecodingFailureValidatesItsValues(TextDecodingFailureReason reason, int? offset, int? eci, bool valid)
    {
        Func<TextDecodingFailure> create = () => new TextDecodingFailure(reason, offset, eci);
        if (valid)
        {
            create().Should().Be(new TextDecodingFailure(reason, offset, eci));
        }
        else
        {
            create.Should().Throw<ArgumentOutOfRangeException>();
        }
    }

    [Fact]
    public void NoEciIsNullEverywhere()
    {
        QrSymbol plain = QrEncoder.Encode("plain", new QrEncodeOptions { CharacterSet = QrCharacterSet.Latin1 });
        BarcodeResult result = BarcodeReader.Read(RasterRenderer.Render(plain, new RasterRenderOptions { ModuleSize = 4 })).Should().ContainSingle().Subject;
        result.Eci.Should().BeNull();
        result.Qr!.Segments.Should().OnlyContain(s => s.Eci == null);

        QrSymbol utf8 = QrEncoder.Encode("ünï", new QrEncodeOptions { CharacterSet = QrCharacterSet.Utf8 });
        BarcodeResult withEci = BarcodeReader.Read(RasterRenderer.Render(utf8, new RasterRenderOptions { ModuleSize = 4 })).Should().ContainSingle().Subject;
        withEci.Eci.Should().Be(26);
        withEci.Qr!.Segments.Should().Contain(s => s.Eci == 26);
    }
}
