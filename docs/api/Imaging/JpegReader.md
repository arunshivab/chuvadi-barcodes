# JpegReader

**Class** in `Chuvadi.Barcodes.Imaging` (Imaging)

Reads JPEG files: baseline, extended sequential and progressive, 8-bit, Huffman-coded.

```csharp
public static class JpegReader
```

## Remarks

One to four components are read (grey, YCbCr, RGB, CMYK, YCCK). 12-bit, arithmetic-coded, lossless and hierarchical files give `ImageDecodingFailure.UnsupportedFeature`. EXIF orientation is reported in `ImageInfo` and never applied to the pixels. Malformed files, including data that ends early or bytes after EOI, give an `ImageDecodingException`.

## Methods

### `Read`

__static__

```csharp
static PixelBuffer Read(ReadOnlySpan<byte> file, ReadLimits? limits = null, CancellationToken cancellationToken = default)
```

Decodes a JPEG file to 8-bit pixels.

**Parameters**

- `file` — The whole file.
- `limits` — Size and memory limits; `ReadLimits.Default` when null.
- `cancellationToken` — Cancels the read.

**Returns:** The pixels. <exception cref="ImageDecodingException">The file is not a valid supported JPEG.</exception> <exception cref="BarcodeLimitExceededException">A limit would be passed.</exception>

**Remarks:** This is a <b>conversion</b>: JPEG is lossy and every decoder's arithmetic differs slightly. Chroma is upsampled by replication; YCbCr becomes RGB by the JFIF equations; CMYK and YCCK become RGB by an approximation without colour management. One- and two-component files give `PixelFormat.Gray8` from the first component; others `PixelFormat.Rgb24`.

### `ReadLuminance`

__static__

```csharp
static LuminanceImage ReadLuminance(ReadOnlySpan<byte> file, ReadLimits? limits = null, CancellationToken cancellationToken = default)
```

Decodes a JPEG file to 8-bit luminance.

**Parameters**

- `file` — The whole file.
- `limits` — Size and memory limits; `ReadLimits.Default` when null.
- `cancellationToken` — Cancels the read.

**Returns:** The luminance image. <exception cref="ImageDecodingException">The file is not a valid supported JPEG.</exception> <exception cref="BarcodeLimitExceededException">A limit would be passed.</exception>

**Remarks:** This is a <b>lossy conversion</b>. For grey and YCbCr files only the first (Y) component is decoded and used as is; RGB files use (299 R + 587 G + 114 B) / 1000; CMYK and YCCK files use the approximation 255 − min(255, 0.299 C + 0.587 M + 0.114 Y + K).

### `ReadInfo`

__static__

```csharp
static ImageInfo ReadInfo(ReadOnlySpan<byte> file)
```

Reads a JPEG file's header: size and EXIF orientation. At most the first 1 MB is scanned.

**Parameters**

- `file` — The file, or at least its first segments.

**Returns:** The image information. <exception cref="ImageDecodingException">No valid frame header was found.</exception>

**Remarks:** A height of 0 means the file defines its height later, in a DNL marker.

---

_Source: [`src/Chuvadi.Barcodes.Imaging/JpegReader.cs`](../../../src/Chuvadi.Barcodes.Imaging/JpegReader.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
