# Chuvadi.Barcodes

**Pure .NET 10 barcode library: QR Code and Micro QR (encode, render, and read from images and
camera photos) and Data Matrix (encode and render), with its own PNG and JPEG readers. Zero
dependencies. Part of the Chuvadi family.**

> **Version 0.2.0.** QR Code Model 2 and Micro QR, encode and read; Data Matrix ECC 200, encode
> only. See the [roadmap](#roadmap) for what comes next.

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

## What 0.2.0 does

| Area | Coverage |
|------|----------|
| QR Code Model 2 | Encode and read: versions 1–40, levels L/M/Q/H, numeric, alphanumeric, byte and Kanji modes, ECI, GS1 and AIM FNC1, structured append (encode, read and assemble) |
| Micro QR | Encode and read: M1–M4 |
| Data Matrix ECC 200 | Encode only: 23 square sizes to 132×132 and 6 rectangles, all six encodations, ECI, GS1 and AIM FNC1, macros, reader programming. Not 144×144, structured append or DMRE |
| Reading | Clean images, scans and camera photos: rotation, perspective, blur, noise, uneven light, curl, creased paper; light-on-dark and mirrored codes; `ReadEffort` `Fast`, `Normal`, `Thorough` |
| Image formats | PNG (every colour type and bit depth, Adam7) and baseline/progressive JPEG, our own readers |
| Output | SVG, PNG (exact integer module size), greyscale raster |
| Safety | Limits on image size, working memory, finder candidates, decode attempts and results (`ReadLimits`, with `ForTrustedInput()` to lift them), and cancellation; hostile-input and fuzz tested |
| Platforms | Trimmable and NativeAOT-compatible (checked in CI); builds for WebAssembly |

## Reading accuracy

All numbers come with their conditions; the full per-condition and per-level tables are in
[`docs/design/08-0.2.0-benchmark.md`](docs/design/08-0.2.0-benchmark.md) (0.1.0's are in
[`06`](docs/design/06-0.1.0-benchmark.md)). A read counts only when the result holds exactly the
expected bytes. Oracles, run as black boxes: ZXing.Net 0.16.11 (TryHarder, QR only) and zxing-cpp
3.2.2 (its defaults plus `try_denoise`).

**Synthetic camera images** (5,760: 8 conditions × 8 severity levels; QR 4,480, Micro QR 1,280),
percentage read:

| Condition | QR: ours | QR: ZXing.Net | QR: zxing-cpp | Micro QR: ours | Micro QR: zxing-cpp |
|---|---|---|---|---|---|
| Rotation | 100.0 | 61.6 | 97.7 | 100.0 | 85.6 |
| Perspective (tilt to 45°) | 84.1 | 15.2 | 62.0 | 60.0 | 55.6 |
| Blur | 37.5 | 13.0 | 27.0 | 36.2 | 20.6 |
| Noise | 62.0 | 7.5 | 31.2 | 52.5 | 20.0 |
| Scale (1.5–12 px/module) | 100.0 | 38.2 | 82.7 | 100.0 | 62.5 |
| Light (to a hard shadow) | 97.7 | 45.7 | 89.3 | 81.9 | 59.4 |
| JPEG (quality to 20) | 100.0 | 67.3 | 99.5 | 100.0 | 92.5 |
| Curl | 100.0 | 57.5 | 97.9 | 100.0 | 88.1 |
| **All** | **85.2** | 38.3 | 73.4 | **78.8** | 60.5 |

For QR, zxing-cpp 3.2.2 reads no camera image that this reader misses. For Micro QR it reads 15
that we don't, most under strong perspective.

**Real phone photos** of printed test sheets (200 photos from two phones, three lights, 0–45°,
flat, curled, crumpled and on screen; half held out from all tuning). On the **104 held-out
photos (273 target codes)**, percentage of codes read:

| Condition | Ours | ZXing.Net (QR codes only) | zxing-cpp |
|---|---|---|---|
| All | **65.9** | 15.0 | **65.9** |
| Straight on (0°) | **77.5** | 37.5 | 73.5 |
| 30° | **71.6** | 2.9 | 69.1 |
| 45° | 47.8 | 0.0 | **54.4** |
| QR codes (single targets) | 87.7 | 20.0 | **89.2** |
| Micro QR codes | **96.2** | – | 92.3 |
| Dense page of 14 codes | **53.8** | 13.0 | **53.8** |
| Crumpled page | **42.9** | 15.4 | 21.4 |

**Plainly:** on synthetic images this reader is ahead of both oracles in every condition. On
real photos it is level with zxing-cpp overall (0.1.0 was 9 points behind), ahead straight on,
at 30°, on Micro QR and on crumpled paper, and still behind at 45° tilt and on far codes.
**Wrong reads: none**, on both corpora. These photos are shoot 1's held-out half; a new held-out
set (shoot 2) judges 0.2.0 once it is taken and sealed.

Known gaps, for a later version:

- **Steep tilt (45°) and far codes** on real photos.
- **Micro QR under strong perspective.**
- **Heavy blur** (σ 0.75 modules and up).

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
| `Chuvadi.Barcodes.Encoders` | QR Code, Micro QR and Data Matrix encoders |
| `Chuvadi.Barcodes.Decoders` | QR Code and Micro QR reader, structured-append assembly |
| `Chuvadi.Barcodes.Imaging` | PNG and JPEG readers (and the PNG writer used by rendering) |
| `Chuvadi.Barcodes.Rendering` | SVG, PNG and raster output |

`Chuvadi.Barcodes.Payloads` is reserved for typed payload parsers and is not published in 0.2.0.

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
| 0.1.0 | QR Code and Micro QR encode and read; own PNG/JPEG readers; SVG/PNG rendering | Released |
| 0.2.0 | Data Matrix ECC 200, encode only (not 144×144, structured append or DMRE); a stronger QR and Micro QR reader | This release |
| Next | Data Matrix reading; Code 128 / GS1-128, Code 93, EAN-13/8, UPC-A/E (read by default); Code 39, ITF and Codabar (read on request); Code 11, MSI and Pharmacode (encode only); GS1 element strings and Digital Link parsing; the reader gaps above | Planned (Rule 5 list approved) |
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
