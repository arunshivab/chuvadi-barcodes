# Chuvadi.Barcodes

**Pure .NET 10 QR Code and Micro QR library: encode, render, and read from images and camera
photos, with its own PNG and JPEG readers. Zero dependencies. Part of the Chuvadi family.**

> **Version 0.1.0.** QR Code Model 2 and Micro QR, encode and read. More symbologies are
> planned for 0.2.0; see the [roadmap](#roadmap).

## Quick start

Encode and render:

```csharp
using Chuvadi.Barcodes.Encoders;
using Chuvadi.Barcodes.Rendering;

QrSymbol qr = QrEncoder.Encode("https://example.org");
string svg = SvgRenderer.Render(qr);
byte[] png = PngRenderer.Render(qr, new PngRenderOptions { ModuleSize = 8 });
```

Read a photo or a scan:

```csharp
using Chuvadi.Barcodes;
using Chuvadi.Barcodes.Decoders;
using Chuvadi.Barcodes.Imaging;

LuminanceImage image = ImageReader.ReadLuminance(File.ReadAllBytes("photo.jpg"));
foreach (BarcodeResult result in BarcodeReader.Read(image))
{
    Console.WriteLine($"{result.Format} {result.SymbologyIdentifier}: {result.Text}");
    Console.WriteLine($"  version {result.Qr?.Version}, corrected codewords {result.Qr?.CorrectedCodewords}");
}
```

`BarcodeResult` holds what every symbology has (format, bytes, text, symbology identifier, GS1
flag, ECI, structured append, corners); what is particular to the QR family (version, mask,
error-correction level, segments, how much correction was needed) is in `result.Qr`.

Command line (from the repo):

```
dotnet run --project examples/Chuvadi.Barcodes.Cli -- encode qr "Hello" hello.png
dotnet run --project examples/Chuvadi.Barcodes.Cli -- read hello.png
```

## What 0.1.0 does

| Area | Coverage |
|------|----------|
| QR Code Model 2 | Encode and read: versions 1–40, levels L/M/Q/H, numeric, alphanumeric, byte and Kanji modes, ECI, GS1 and AIM FNC1, structured append (encode, read and assemble) |
| Micro QR | Encode and read: M1–M4 |
| Reading | Clean images, scans and camera photos: rotation, perspective, blur, noise, uneven light, curl, creased paper; light-on-dark and mirrored codes; `ReadEffort` `Fast`, `Normal`, `Thorough` |
| Image formats | PNG (every colour type and bit depth, Adam7) and baseline/progressive JPEG, our own readers |
| Output | SVG, PNG (exact integer module size), greyscale raster |
| Safety | Limits on image size, working memory, finder candidates, decode attempts and results (`ReadLimits`, with `ForTrustedInput()` to lift them), and cancellation; hostile-input and fuzz tested |
| Platforms | Trimmable and NativeAOT-compatible (checked in CI); builds for WebAssembly |

## Reading accuracy

All numbers come with their conditions; the full per-condition and per-level tables are in
[`docs/design/06-0.1.0-benchmark.md`](docs/design/06-0.1.0-benchmark.md). A read counts only
when the result holds exactly the expected bytes. Oracles, run as black boxes: ZXing.Net
0.16.11 (TryHarder, QR only) and zxing-cpp 3.2.2 (its defaults plus `try_denoise`).

**Synthetic camera images** (5,760: 8 conditions × 8 severity levels; QR 4,480, Micro QR 1,280),
percentage read:

| Condition | QR: ours | QR: ZXing.Net | QR: zxing-cpp | Micro QR: ours | Micro QR: zxing-cpp |
|---|---|---|---|---|---|
| Rotation | 100.0 | 61.6 | 97.7 | 100.0 | 85.6 |
| Perspective (tilt to 45°) | 76.8 | 15.2 | 62.0 | 60.0 | 55.6 |
| Blur | 37.5 | 13.0 | 27.0 | 35.0 | 20.6 |
| Noise | 48.0 | 7.5 | 31.2 | 45.0 | 20.0 |
| Scale (1.5–12 px/module) | 99.8 | 38.2 | 82.7 | 100.0 | 62.5 |
| Light (to a hard shadow) | 87.0 | 45.7 | **89.3** | 73.1 | 59.4 |
| JPEG (quality to 20) | 100.0 | 67.3 | 99.5 | 100.0 | 92.5 |
| Curl | 100.0 | 57.5 | 97.9 | 100.0 | 88.1 |
| **All** | **81.1** | 38.3 | 73.4 | **76.6** | 60.5 |

**Real phone photos** of printed test sheets (200 photos from two phones, three lights, 0–45°,
flat, curled, crumpled and on screen; half held out from all tuning). On the **104 held-out
photos (273 target codes)**, percentage of codes read:

| Condition | Ours | ZXing.Net (QR codes only) | zxing-cpp |
|---|---|---|---|
| All | 57.1 | 15.0 | **65.9** |
| Straight on (0°) | 69.6 | 37.5 | **73.5** |
| 30° | 64.2 | 2.9 | **69.1** |
| 45° | 36.7 | 0.0 | **54.4** |
| QR codes (single targets) | 78.5 | 20.0 | **89.2** |
| Micro QR codes | 84.6 | – | **92.3** |
| Dense page of 14 codes | 45.6 | 13.0 | **53.8** |
| Crumpled page | **28.6** | 15.4 | 21.4 |

**Plainly:** on synthetic images this reader is ahead of both oracles in every condition except
QR under a hard shadow. On real photos it reads more than ZXing.Net in every condition but is
**about 9 points behind zxing-cpp overall**, most at 45° tilt, on dense pages and on one of the
two phones; it is ahead only on crumpled paper. **Wrong reads: none**, on both corpora.

Known causes, planned for 0.2.0:

- **Steep tilt (45°):** finder grouping and sampling under strong perspective.
- **Blurred finder patterns:** a blurred Micro QR finder loses its light separator, and the
  code's axes come out wrong (TRACE T5-19).
- **Dense and crumpled pages:** small codes among many on a crumpled sheet.

## Image decode warnings

The image readers never drop data silently. When a file holds something a reader does not
decode, the result says so in `Warnings` (on `LuminanceImage` and `PixelBuffer`; empty when
there was nothing), as `ImageDecodeWarning` records: the kind, the offset and length of the
bytes concerned, what they were recognised as, and a message for logs. The pixels are never
affected.

Today there is one kind, `TrailingDataIgnored`: phone cameras append a preview JPEG and
vendor blocks after the main image's end marker. The main image is decoded and the trailing
bytes are reported, recognised by signature only (`ImageTrailerContent.EmbeddedJpeg`,
`VendorTrailer`, or `Unknown`).

```csharp
LuminanceImage image = ImageReader.ReadLuminance(File.ReadAllBytes("photo.jpg"));
foreach (ImageDecodeWarning warning in image.Warnings)
{
    Console.WriteLine(warning.Message);
}
```

## Packages

| Package | Purpose |
|---------|---------|
| `Chuvadi.Barcodes` | Core types: formats, bit matrices, luminance images, pixel buffers, limits, symbology identifiers, image decode warnings |
| `Chuvadi.Barcodes.Encoders` | QR Code and Micro QR encoders |
| `Chuvadi.Barcodes.Decoders` | QR Code and Micro QR reader, structured-append assembly |
| `Chuvadi.Barcodes.Imaging` | PNG and JPEG readers (and the PNG writer used by rendering) |
| `Chuvadi.Barcodes.Rendering` | SVG, PNG and raster output |

`Chuvadi.Barcodes.Payloads` is reserved for typed payload parsers and is not published in 0.1.0.

## Building

```bash
dotnet build Chuvadi.Barcodes.slnx
dotnet test Chuvadi.Barcodes.slnx
```

Requires the .NET 10 SDK (pinned in `global.json`). Set `CHUVADI_FUZZ_SCALE` (for example 250)
for a long fuzzing run.

## Roadmap

| Version | Content | State |
|---------|---------|-------|
| 0.1.0 | QR Code and Micro QR encode and read; own PNG/JPEG readers; SVG/PNG rendering | This release |
| 0.2.0 | Data Matrix; Code 128 / GS1-128, Code 93, EAN-13/8, UPC-A/E (read by default); Code 39, ITF and Codabar (read on request); Code 11, MSI and Pharmacode (encode only); GS1 element strings and Digital Link parsing; the reader gaps above | Planned (Rule 5 list approved) |
| Later | rMQR, PDF417 and MicroPDF417, Aztec, MaxiCode, postal codes, more payload types | Not yet planned in detail |

QR Code Model 1 is no longer planned.

## Documentation

The design notes, decisions and the clean-room trace are in [`docs/design/`](docs/design/);
the generated API reference is in [`docs/api/`](docs/api/README.md).

## How correctness is checked

The code is a clean-room implementation written from free public descriptions of the formats;
no other implementation's source is read (`docs/design/cleanroom/`). Other libraries are used
only as **test-only black boxes**: encoder output is compared module for module with
[Zint](https://zint.org.uk) fixtures, symbols are read back by
[ZXing.Net](https://github.com/micjahn/ZXing.Net) and
[zxing-cpp](https://github.com/zxing-cpp/zxing-cpp), and the reader is benchmarked against
both. The published packages have no dependencies beyond .NET itself.

## License

[Apache-2.0](LICENSE).
