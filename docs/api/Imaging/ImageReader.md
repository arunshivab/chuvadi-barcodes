# ImageReader

**Class** in `Chuvadi.Barcodes.Imaging` (Imaging)

Reads PNG or JPEG files, chosen by their signature.

```csharp
public static class ImageReader
```

## Remarks

Anything that is neither gives `ImageDecodingFailure.UnsupportedFormat`. See `PngReader` and `JpegReader` for what each reads and converts.

## Methods

### `Read`

__static__

```csharp
static PixelBuffer Read(ReadOnlySpan<byte> file, ReadLimits? limits = null, CancellationToken cancellationToken = default)
```

Decodes a PNG or JPEG file to 8-bit pixels (a conversion; see `PngReader.Read` and `JpegReader.Read`).

**Parameters**

- `file` — The whole file.
- `limits` — Size and memory limits; `ReadLimits.Default` when null.
- `cancellationToken` — Cancels the read.

**Returns:** The pixels. <exception cref="ImageDecodingException">The file is not a valid PNG or supported JPEG.</exception> <exception cref="BarcodeLimitExceededException">A limit would be passed.</exception>

### `ReadLuminance`

__static__

```csharp
static LuminanceImage ReadLuminance(ReadOnlySpan<byte> file, ReadLimits? limits = null, CancellationToken cancellationToken = default)
```

Decodes a PNG or JPEG file to 8-bit luminance (a lossy conversion; see `PngReader.ReadLuminance` and `JpegReader.ReadLuminance`).

**Parameters**

- `file` — The whole file.
- `limits` — Size and memory limits; `ReadLimits.Default` when null.
- `cancellationToken` — Cancels the read.

**Returns:** The luminance image. <exception cref="ImageDecodingException">The file is not a valid PNG or supported JPEG.</exception> <exception cref="BarcodeLimitExceededException">A limit would be passed.</exception>

### `ReadInfo`

__static__

```csharp
static ImageInfo ReadInfo(ReadOnlySpan<byte> file)
```

Reads a PNG or JPEG file's header.

**Parameters**

- `file` — The file, or at least its header.

**Returns:** The image information. <exception cref="ImageDecodingException">The header is not valid.</exception>

---

_Source: [`src/Chuvadi.Barcodes.Imaging/ImageReader.cs`](../../../src/Chuvadi.Barcodes.Imaging/ImageReader.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
