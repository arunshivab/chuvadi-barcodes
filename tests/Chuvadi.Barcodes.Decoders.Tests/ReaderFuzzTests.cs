using System;
using System.Threading;
using Chuvadi.Barcodes.Decoders.QrFamily;
using Chuvadi.Barcodes.Decoders.Tests.Support;
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;
using FluentAssertions;
using Xunit;

namespace Chuvadi.Barcodes.Decoders.Tests;

/// <summary>Seeded random inputs: the reader may only return results or throw documented exceptions; results from damaged real symbols are never wrong.</summary>
public sealed class ReaderFuzzTests
{
    [Fact]
    public void RandomImagesNeverThrowOrMisread()
    {
        Random random = new(11);
        for (int round = 0; round < 150; round++)
        {
            int w = 40 + random.Next(400);
            int h = 40 + random.Next(400);
            Scene scene = new(w, h, random.Next(256));
            byte[] pixels = new byte[w * h];
            random.NextBytes(pixels);
            LuminanceImage image = round % 3 == 0
                ? LuminanceImage.FromGray8(pixels, w, h, w)
                : scene.Noise(random.Next(5, 80), round).Blur(random.NextDouble() * 2).ToImage();
            BarcodeReader.Read(image).Should().BeEmpty();
        }
    }

    [Fact]
    public void DamagedSymbolsGiveTheRightTextOrNothing()
    {
        Random random = new(12);
        int read = 0;
        for (int round = 0; round < 120; round++)
        {
            string text = "fuzz " + round;
            LuminanceImage symbol = RasterRenderer.Render(QrEncoder.Encode(text, new QrEncodeOptions { Version = 1 + (round % 6) }), new RasterRenderOptions { ModuleSize = 1 });
            Scene scene = new(symbol.Width * 5, symbol.Width * 5, 240);
            scene.Place(symbol, Scene.Square(symbol.Width * 2.5, symbol.Width * 2.5, symbol.Width * 4, random.Next(360)));
            LuminanceImage clean = scene.Blur(0.6).ToImage();
            byte[] pixels = clean.Pixels.ToArray();

            // Splash random rectangles over the symbol.
            for (int k = 0; k < 1 + random.Next(6); k++)
            {
                int x0 = random.Next(clean.Width);
                int y0 = random.Next(clean.Height);
                int rw = 1 + random.Next(clean.Width / 6);
                int rh = 1 + random.Next(clean.Height / 6);
                byte value = (byte)random.Next(256);
                for (int y = y0; y < Math.Min(clean.Height, y0 + rh); y++)
                {
                    for (int x = x0; x < Math.Min(clean.Width, x0 + rw); x++)
                    {
                        pixels[(y * clean.Width) + x] = value;
                    }
                }
            }

            foreach (BarcodeResult result in BarcodeReader.Read(LuminanceImage.FromGray8(pixels, clean.Width, clean.Height, clean.Width)))
            {
                result.Text.Should().Be(text, "a result is never wrong");
                read++;
            }
        }

        read.Should().BeGreaterThan(20);
    }

    [Fact]
    public void RandomGridsNeverThrow()
    {
        Random random = new(13);
        for (int round = 0; round < 3000; round++)
        {
            int version = 1 + random.Next(40);
            ModuleSamples samples = new((4 * version) + 17);
            for (int r = 0; r < samples.Size; r++)
            {
                for (int c = 0; c < samples.Size; c++)
                {
                    samples[r, c] = random.Next(2) == 1;
                    if (random.Next(20) == 0)
                    {
                        samples.MarkUnsure(r, c);
                    }
                }
            }

            _ = QrSymbolDecoder.Decode(samples, DefaultTextEncoding.Utf8IfValid, CancellationToken.None);
        }
    }
}
