using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Chuvadi.Barcodes.Encoders;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Rendering.Tests;

public sealed class RendererTests
{
    private static readonly QrSymbol Symbol = QrEncoder.Encode("HELLO WORLD", new QrEncodeOptions { ErrorCorrection = QrErrorCorrectionLevel.M, Mask = 2 });

    [Fact]
    public void SvgHasOneMergedPathAndTheQuietZone()
    {
        string svg = SvgRenderer.Render(Symbol);
        svg.Should().StartWith("<svg xmlns=\"http://www.w3.org/2000/svg\" version=\"1.1\" width=\"116\" height=\"116\" viewBox=\"0 0 29 29\"");
        svg.Should().Contain("<rect width=\"29\" height=\"29\" fill=\"#FFFFFF\"/>");
        CountOf(svg, "<path ").Should().Be(1);
        svg.Should().Contain("M4,4h7v1h-7z", "the top-left finder row starts at the quiet zone");
    }

    [Fact]
    public void SvgTitleIsEscapedAndControlCharactersAreRejected()
    {
        SvgRenderer.Render(Symbol, new SvgRenderOptions { Title = "A&B <\"x\">'" }).Should().Contain("<title>A&amp;B &lt;&quot;x&quot;&gt;&apos;</title>");
        Action bad = () => SvgRenderer.Render(Symbol, new SvgRenderOptions { Title = "bell\u0007" });
        bad.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("#000")]
    [InlineData("000000")]
    [InlineData("#00000G")]
    [InlineData("black")]
    [InlineData("#0000000")]
    public void ColoursMustBeStrictHex(string colour)
    {
        Action render = () => SvgRenderer.Render(Symbol, new SvgRenderOptions { DarkColor = colour });
        render.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void TransparentBackgroundAndAlphaAreWritten()
    {
        string svg = SvgRenderer.Render(Symbol, new SvgRenderOptions { LightColor = null, DarkColor = "#11223380" });
        svg.Should().NotContain("<rect");
        svg.Should().Contain("fill=\"#112233\" fill-opacity=\"0.502\"");
    }

    [Fact]
    public void SvgModuleSizeLimitApplies()
    {
        Action render = () => SvgRenderer.Render(Symbol, new SvgRenderOptions { ModuleSize = 1001 });
        render.Should().Throw<BarcodeLimitExceededException>().Which.LimitName.Should().Be("MaxSvgModuleSize");
        SvgRenderer.Render(Symbol, new SvgRenderOptions { ModuleSize = 1001, Limits = RenderLimits.ForTrustedInput() }).Should().Contain("width=\"29029\"");
    }

    [Fact]
    public void PngIsOneBitIndexedWithValidChunksAndExactPixels()
    {
        byte[] png = PngRenderer.Render(Symbol, new PngRenderOptions { ModuleSize = 3, Dpi = 300 });
        Dictionary<string, byte[]> chunks = ReadChunks(png);
        byte[] ihdr = chunks["IHDR"];
        BinaryPrimitives.ReadInt32BigEndian(ihdr).Should().Be(87);
        ihdr[8].Should().Be(1);
        ihdr[9].Should().Be(3);
        chunks["PLTE"].Should().Equal(255, 255, 255, 0, 0, 0);
        chunks.Should().NotContainKey("tRNS");
        BinaryPrimitives.ReadInt32BigEndian(chunks["pHYs"]).Should().Be(11811);

        byte[] rows = Inflate(chunks["IDAT"]);
        int rowBytes = 1 + ((87 + 7) / 8);
        rows.Length.Should().Be(87 * rowBytes);
        for (int y = 0; y < 87; y++)
        {
            rows[y * rowBytes].Should().Be(0);
            for (int x = 0; x < 87; x++)
            {
                bool dark = (rows[(y * rowBytes) + 1 + (x >> 3)] & (0x80 >> (x & 7))) != 0;
                int mx = (x / 3) - 4;
                int my = (y / 3) - 4;
                bool expected = mx >= 0 && my >= 0 && mx < 21 && my < 21 && Symbol.Matrix[mx, my];
                dark.Should().Be(expected);
            }
        }
    }

    [Fact]
    public void PngTransparencyUsesTrns()
    {
        Dictionary<string, byte[]> chunks = ReadChunks(PngRenderer.Render(Symbol, new PngRenderOptions { LightColor = null }));
        chunks["tRNS"].Should().Equal(0, 255);
    }

    [Fact]
    public void PngPixelLimitApplies()
    {
        Action render = () => PngRenderer.Render(Symbol, new PngRenderOptions { ModuleSize = 200 });
        render.Should().Throw<BarcodeLimitExceededException>().Which.LimitName.Should().Be("MaxPixels");
    }

    [Fact]
    public void PngIsDeterministic() =>
        PngRenderer.Render(Symbol).Should().Equal(PngRenderer.Render(Symbol));

    [Fact]
    public void RasterUsesZeroForDarkAnd255ForLight()
    {
        MicroQrSymbol micro = MicroQrEncoder.Encode("12345");
        LuminanceImage image = RasterRenderer.Render(micro, new RasterRenderOptions { ModuleSize = 2 });
        image.Width.Should().Be((13 + 4) * 2);
        image.Pixels.Span[0].Should().Be(255);
        image.Pixels.Span[(4 * image.Stride) + 4].Should().Be(0, "the finder corner starts after the 2-module quiet zone");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ModuleSizeMustBePositive(int size)
    {
        Action render = () => RasterRenderer.Render(Symbol, new RasterRenderOptions { ModuleSize = size });
        render.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void QuietZoneCanBeChosen()
    {
        RasterRenderer.Render(Symbol, new RasterRenderOptions { QuietZone = 0, ModuleSize = 1 }).Width.Should().Be(21);
        Action tooBig = () => RasterRenderer.Render(Symbol, new RasterRenderOptions { QuietZone = 65 });
        tooBig.Should().Throw<ArgumentOutOfRangeException>();
    }

    private static int CountOf(string text, string part)
    {
        int count = 0;
        for (int i = text.IndexOf(part, StringComparison.Ordinal); i >= 0; i = text.IndexOf(part, i + 1, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    private static Dictionary<string, byte[]> ReadChunks(byte[] png)
    {
        png.AsSpan(0, 8).ToArray().Should().Equal(0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A);
        Dictionary<string, byte[]> chunks = new(StringComparer.Ordinal);
        int offset = 8;
        while (offset < png.Length)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(offset));
            string type = Encoding.ASCII.GetString(png, offset + 4, 4);
            byte[] data = png.AsSpan(offset + 8, length).ToArray();
            uint crc = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(offset + 8 + length));
            crc.Should().Be(Crc32Shim.Compute(png.AsSpan(offset + 4, 4 + length)), type);
            chunks[type] = data;
            offset += 12 + length;
        }

        return chunks;
    }

    private static byte[] Inflate(byte[] zlib)
    {
        using MemoryStream input = new(zlib);
        using ZLibStream inflate = new(input, CompressionMode.Decompress);
        using MemoryStream output = new();
        inflate.CopyTo(output);
        return output.ToArray();
    }
}
