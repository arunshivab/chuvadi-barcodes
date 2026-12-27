using System;
using System.Collections.Generic;
using System.Linq;
using Chuvadi.Barcodes.Decoders.Tests.Support;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>Rule 5 B-53: structured-append sets read from one image and put back together.</summary>
public sealed class StructuredAppendAssemblerTests
{
    private static IReadOnlyList<BarcodeResult> ReadSet(string text, QrCharacterSet charset, int seed)
    {
        IReadOnlyList<QrSymbol> parts = QrEncoder.EncodeStructuredAppend(text, new QrStructuredAppendOptions { MaxVersion = 6, CharacterSet = charset });
        int columns = 4;
        int cell = 170;
        Scene scene = new(columns * cell, ((parts.Count + columns - 1) / columns) * cell, 240);
        Random random = new(seed);
        int[] slots = Enumerable.Range(0, parts.Count).OrderBy(_ => random.Next()).ToArray();
        for (int i = 0; i < parts.Count; i++)
        {
            LuminanceImage image = RasterRenderer.Render(parts[i], new RasterRenderOptions { ModuleSize = 1 });
            int slot = slots[i];
            scene.Place(image, Scene.Square(((slot % columns) * cell) + (cell / 2.0), ((slot / columns) * cell) + (cell / 2.0), cell * 0.85, random.Next(-20, 20)));
        }

        IReadOnlyList<BarcodeResult> results = BarcodeReader.Read(scene.Blur(0.4).ToImage());
        results.Should().HaveCount(parts.Count);
        return results;
    }

    [Theory]
    [InlineData(QrCharacterSet.Auto, "Structured append across many symbols: part text. ")]
    [InlineData(QrCharacterSet.Utf8, "Strukturierte Übertragung – ünïcödé ✓ ")]
    [InlineData(QrCharacterSet.ShiftJis, "構造的連接のテスト。")]
    public void ReassemblesASetReadFromOneImage(QrCharacterSet charset, string unit)
    {
        string text = string.Concat(Enumerable.Repeat(unit, 6));
        IReadOnlyList<BarcodeResult> results = ReadSet(text, charset, 1);
        AssembledMessage message = QrStructuredAppendAssembler.Assemble(results).Should().ContainSingle().Subject;
        message.Complete.Should().BeTrue();
        message.ParityMatches.Should().BeTrue();
        message.MissingIndexes.Should().BeEmpty();
        message.Text.Should().Be(text);
        message.Parts.Select(p => p.StructuredAppend!.Index).Should().Equal(Enumerable.Range(0, message.Count));
    }

    [Fact]
    public void ReportsMissingPartsAndIgnoresDuplicates()
    {
        string text = string.Concat(Enumerable.Repeat("Missing and duplicate parts. ", 8));
        List<BarcodeResult> results = [.. ReadSet(text, QrCharacterSet.Auto, 2)];
        results.Count.Should().BeGreaterThan(2);
        BarcodeResult removed = results.First(r => r.StructuredAppend!.Index == 1);
        results.Remove(removed);
        results.Add(results[0]); // the same part read twice
        AssembledMessage message = QrStructuredAppendAssembler.Assemble(results).Should().ContainSingle().Subject;
        message.Complete.Should().BeFalse();
        message.MissingIndexes.Should().Equal(1);
        message.ConflictingIndexes.Should().BeEmpty();
        message.Text.Should().BeNull();
        message.TextError.Should().BeNull();
    }

    [Fact]
    public void ReportsConflictsWithoutResolvingThem()
    {
        BarcodeResult a0 = Part(0, 2, 0x41 ^ 0x42, "A");
        BarcodeResult a1 = Part(1, 2, 0x41 ^ 0x42, "B");
        BarcodeResult other1 = Part(1, 2, 0x41 ^ 0x42, "C");
        AssembledMessage message = QrStructuredAppendAssembler.Assemble([a0, a1, other1]).Should().ContainSingle().Subject;
        message.ConflictingIndexes.Should().Equal(1);
        message.Complete.Should().BeFalse();
        message.Bytes.ToArray().Should().Equal((byte)'A');

        AssembledMessage clean = QrStructuredAppendAssembler.Assemble([a1, a0]).Should().ContainSingle().Subject;
        clean.Complete.Should().BeTrue();
        clean.Text.Should().Be("AB");
    }

    [Fact]
    public void FlagsAParityMismatch()
    {
        AssembledMessage message = QrStructuredAppendAssembler.Assemble([Part(0, 2, 7, "A"), Part(1, 2, 7, "B")]).Should().ContainSingle().Subject;
        message.MissingIndexes.Should().BeEmpty();
        message.ParityMatches.Should().BeFalse();
        message.Complete.Should().BeFalse();
    }

    [Fact]
    public void KeepsSeparateSetsApartAndIgnoresPlainSymbols()
    {
        BarcodeResult plain = new(new SymbolContent { Bytes = [1], Segments = [] }, BarcodeFormat.QrCode, [], false, false);
        IReadOnlyList<AssembledMessage> messages = QrStructuredAppendAssembler.Assemble([Part(0, 2, 0x41 ^ 0x42, "A"), Part(1, 2, 0x41 ^ 0x42, "B"), Part(0, 3, 9, "X"), plain]);
        messages.Should().HaveCount(2);
        messages.Select(m => m.Parity).Should().BeInAscendingOrder();
    }

    private static BarcodeResult Part(int index, int count, int parity, string text)
    {
        byte[] bytes = System.Text.Encoding.ASCII.GetBytes(text);
        DecodedSegment segment = new(DecodedSegmentMode.Byte, -1, bytes.Length, bytes);
        SymbolContent content = new() { Bytes = bytes, Segments = [segment], Text = text, StructuredAppend = new QrStructuredAppendInfo(index, count, parity) };
        return new BarcodeResult(content, BarcodeFormat.QrCode, [], false, false);
    }
}
