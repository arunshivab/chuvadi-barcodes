using System;
using System.Collections.Generic;
using System.Text;
using Chuvadi.Barcodes.Encoders.Tests.Support;
using FluentAssertions;
using Xunit;
using ZXing;

namespace Chuvadi.Barcodes.Encoders.Tests;

/// <summary>Round trips through ZXing.Net (black-box decoder, test only).</summary>
public sealed class QrRoundTripTests
{
    public static IEnumerable<object[]> CapacityCases()
    {
        foreach (object[] row in ZintFixture.InFolder("qr-capacity"))
        {
            string path = (string)row[0];
            if (path.EndsWith("-max.txt", StringComparison.Ordinal))
            {
                yield return row;
            }
        }
    }

    [Theory]
    [MemberData(nameof(CapacityCases))]
    public void EveryVersionLevelAndModeAtCapacityDecodes(string path)
    {
        ZintFixture fixture = ZintFixture.Load(path);
        QrSymbol symbol = QrFixtureTests.Encode(fixture);
        string text = Encoding.UTF8.GetString(ZintFixture.Hex(fixture.Get("data-hex")!));
        Result? result = ZxingOracle.Decode(symbol, fixture.Get("charset") == "ShiftJis" ? "SHIFT_JIS" : "ISO-8859-1");
        result.Should().NotBeNull();
        result!.Text.Should().Be(text);
    }

    [Theory]
    [InlineData("தமிழ் உரை 123", QrCharacterSet.Auto)]
    [InlineData("Ελληνικά and English", QrCharacterSet.Utf8)]
    [InlineData("Café crème", QrCharacterSet.Latin1)]
    [InlineData("漢字とカナ ABC 123", QrCharacterSet.ShiftJis)]
    public void TextRoundTrips(string text, QrCharacterSet characterSet)
    {
        QrSymbol symbol = QrEncoder.Encode(text, new QrEncodeOptions { CharacterSet = characterSet });
        ZxingOracle.Decode(symbol)!.Text.Should().Be(text);
    }

    [Fact]
    public void StructuredAppendSetCarriesIndexCountAndParity()
    {
        string text = string.Concat(System.Linq.Enumerable.Repeat("Structured append round trip 0123456789. ", 12));
        IReadOnlyList<QrSymbol> set = QrEncoder.EncodeStructuredAppend(text, new QrStructuredAppendOptions { MaxVersion = 5 });
        set.Count.Should().BeGreaterThan(1);
        int parity = 0;
        foreach (byte b in Encoding.Latin1.GetBytes(text))
        {
            parity ^= b;
        }

        StringBuilder joined = new();
        for (int i = 0; i < set.Count; i++)
        {
            set[i].Version.Should().Be(set[0].Version);
            set[i].StructuredAppend.Should().Be(new QrStructuredAppendInfo(i, set.Count, parity));
            Result result = ZxingOracle.Decode(set[i])!;
            int sequence = (int)result.ResultMetadata[ResultMetadataType.STRUCTURED_APPEND_SEQUENCE];
            ((sequence >> 4) & 0xF).Should().Be(i);
            (sequence & 0xF).Should().Be(set.Count - 1);
            ((int)result.ResultMetadata[ResultMetadataType.STRUCTURED_APPEND_PARITY]).Should().Be(parity);
            joined.Append(result.Text);
        }

        joined.ToString().Should().Be(text);
    }

    [Fact]
    public void Gs1SymbolDecodesWithGroupSeparators()
    {
        string element = "0109501101530003" + "17251231" + "10ABC123\u001d" + "21XYZ%42";
        QrSymbol symbol = QrEncoder.Encode(element, new QrEncodeOptions { Fnc1 = QrFnc1Mode.Gs1 });
        Result result = ZxingOracle.Decode(symbol)!;
        result.Text.Should().Be(element);
        ((string)result.ResultMetadata[ResultMetadataType.SYMBOLOGY_IDENTIFIER]).Should().Be("]Q3");
    }
}
