using System;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Encoders.Tests;

public sealed class MicroQrEncoderBehaviourTests
{
    [Fact]
    public void LevelLNeverSelectsM1()
    {
        MicroQrEncoder.Encode("12345").Version.Should().Be(2);
        MicroQrEncoder.Encode("12345", new MicroQrEncodeOptions { ErrorCorrection = MicroQrErrorCorrectionLevel.DetectionOnly }).Version.Should().Be(1);
    }

    [Fact]
    public void ByteModeNeedsM3OrLarger()
    {
        MicroQrEncoder.Encode("abc").Version.Should().BeGreaterThanOrEqualTo(3);
        Action m2 = () => MicroQrEncoder.Encode("abc", new MicroQrEncodeOptions { Version = 2 });
        m2.Should().Throw<BarcodeEncodingException>().Which.Reason.Should().Be(BarcodeEncodingFailure.ModeNotAllowed);
    }

    [Fact]
    public void Utf8AndEciAreNotAvailable()
    {
        Action utf8 = () => MicroQrEncoder.Encode("abc", new MicroQrEncodeOptions { CharacterSet = QrCharacterSet.Utf8 });
        utf8.Should().Throw<ArgumentException>();
        Action eci = () => MicroQrEncoder.Encode([QrSegment.Eci(26), QrSegment.Bytes([0x41])]);
        eci.Should().Throw<BarcodeEncodingException>().Which.Reason.Should().Be(BarcodeEncodingFailure.FeatureNotAllowed);
        Action notLatin1 = () => MicroQrEncoder.Encode("Ω");
        notLatin1.Should().Throw<BarcodeEncodingException>().Which.Reason.Should().Be(BarcodeEncodingFailure.UnencodableCharacter);
    }

    [Theory]
    [InlineData(1, MicroQrErrorCorrectionLevel.L)]
    [InlineData(2, MicroQrErrorCorrectionLevel.DetectionOnly)]
    [InlineData(3, MicroQrErrorCorrectionLevel.Q)]
    [InlineData(5, MicroQrErrorCorrectionLevel.L)]
    public void ImpossibleVersionLevelPairsAreArgumentErrors(int version, MicroQrErrorCorrectionLevel level)
    {
        Action encode = () => MicroQrEncoder.Encode("1", new MicroQrEncodeOptions { Version = version, ErrorCorrection = level });
        encode.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void MaskOutOfRangeIsAnArgumentError()
    {
        Action encode = () => MicroQrEncoder.Encode("1", new MicroQrEncodeOptions { Mask = 4 });
        encode.Should().Throw<ArgumentOutOfRangeException>();
    }
}
