# PngReader

**Class** in `Chuvadi.Barcodes.Imaging` (Imaging)

Reads PNG files.

```csharp
public static class PngReader
```

## Remarks

Every colour type, bit depth and interlace method of the PNG specification is read; every chunk's CRC is checked; malformed files give an `ImageDecodingException`. Gamma, colour-space and significant-bits chunks are ignored. For animated PNG, the default image is returned.

## Methods

### `Read`

__static__

```csharp
static PixelBuffer Read(ReadOnlySpan<byte> file, ReadLimits? limits = null, CancellationToken cancellationToken = default)
```

Decodes a PNG file to 8-bit pixels.

**Parameters**

- `file` — The whole file.
- `limits` — Size and memory limits; `ReadLimits.Default` when null.
- `cancellationToken` — Cancels the read.

**Returns:** The pixels. <exception cref="ImageDecodingException">The file is not a valid PNG.</exception> <exception cref="BarcodeLimitExceededException">A limit would be passed.</exception>

**Remarks:** This is a <b>conversion</b>, not the file's own values: 16-bit samples become 8-bit by round(v × 255 / 65535) (lossy), low bit depths are scaled to 0–255 and palettes are expanded. The format is `PixelFormat.Gray8` for greyscale without transparency, `PixelFormat.Rgb24` for colour or palette without transparency, and `PixelFormat.Rgba32` otherwise (alpha kept as stored).

### `ReadLuminance`

__static__

```csharp
static LuminanceImage ReadLuminance(ReadOnlySpan<byte> file, ReadLimits? limits = null, CancellationToken cancellationToken = default)
```

Decodes a PNG file to 8-bit luminance.

**Parameters**

- `file` — The whole file.
- `limits` — Size and memory limits; `ReadLimits.Default` when null.
- `cancellationToken` — Cancels the read.

**Returns:** The luminance image. <exception cref="ImageDecodingException">The file is not a valid PNG.</exception> <exception cref="BarcodeLimitExceededException">A limit would be passed.</exception>

**Remarks:** This is a <b>lossy conversion</b>: colour becomes grey by (299 R + 587 G + 114 B) / 1000 (rounded), alpha is composited over white, and 16-bit samples are first reduced to 8-bit.

### `ReadInfo`

__static__

```csharp
static ImageInfo ReadInfo(ReadOnlySpan<byte> file)
```

Reads a PNG file's header: size and EXIF orientation. Chunks are checked up to the first IDAT.

**Parameters**

- `file` — The file, or at least its chunks up to the first IDAT.

**Returns:** The image information. <exception cref="ImageDecodingException">The header is not valid PNG.</exception>

---

_Source: [`src/Chuvadi.Barcodes.Imaging/PngReader.cs`](../../../src/Chuvadi.Barcodes.Imaging/PngReader.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
