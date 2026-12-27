# LuminanceImage

**Class** in `Chuvadi.Barcodes` (Core)

An immutable 8-bit greyscale image (0 = black, 255 = white), the input the reader works on.

```csharp
public sealed class LuminanceImage
```

## Properties

### `Width`

```csharp
int Width
```

Gets the width in pixels.

### `Height`

```csharp
int Height
```

Gets the height in pixels.

### `Stride`

```csharp
int Stride
```

Gets the number of bytes from the start of one row to the start of the next.

### `Pixels`

```csharp
ReadOnlyMemory<byte> Pixels => _pixels
```

Gets the pixel bytes, row by row, `Stride` bytes apart.

### `Warnings`

```csharp
IReadOnlyList<ImageDecodeWarning> Warnings
```

Gets what the decoder that made this image did not decode, such as data after a JPEG's end (Rule 5 T5-16); empty when there was nothing, and for images made from the caller's pixels.

## Methods

### `FromGray8`

__static__

```csharp
static LuminanceImage FromGray8(ReadOnlyMemory<byte> gray, int width, int height, int stride)
```

Wraps 8-bit grey pixels without copying them.

**Parameters**

- `gray` — The pixels; the caller must not change them while the image is in use.
- `width` — Width in pixels, at least 1.
- `height` — Height in pixels, at least 1.
- `stride` — Bytes from one row start to the next, at least `width`.

**Returns:** The image. <exception cref="ArgumentOutOfRangeException">A size is out of range.</exception> <exception cref="ArgumentException">The buffer is too short for the sizes given.</exception>

### `FromPixels`

__static__

```csharp
static LuminanceImage FromPixels(PixelBuffer pixels, ReadLimits? limits = null, System.Threading.CancellationToken cancellationToken = default)
```

Converts pixels to luminance (a lossy conversion): Y = 0.299 R + 0.587 G + 0.114 B, rounded (ITU-T T.871, clause 7); alpha is composited over white.

**Parameters**

- `pixels` — The pixels.
- `limits` — Limits, or `null` for `ReadLimits.Default`.
- `cancellationToken` — Cancels the call.

**Returns:** A new image owning its pixels (a Gray8 input without padding is still copied, so later changes to the input don't affect it). <exception cref="BarcodeLimitExceededException">The image passes a limit.</exception>

---

_Source: [`src/Chuvadi.Barcodes/LuminanceImage.cs`](../../../src/Chuvadi.Barcodes/LuminanceImage.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
