# PixelBuffer

**Class** in `Chuvadi.Barcodes` (Core)

An image as 8-bit pixels with a row stride. Wraps the memory it is given without copying it.

```csharp
public sealed class PixelBuffer
```

## Remarks

The caller must not change the memory while a read that uses the buffer is running.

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

### `Format`

```csharp
PixelFormat Format
```

Gets the pixel layout.

### `Pixels`

```csharp
ReadOnlyMemory<byte> Pixels
```

Gets the pixel bytes.

### `Warnings`

```csharp
IReadOnlyList<ImageDecodeWarning> Warnings
```

Gets what the decoder that made this buffer did not decode, such as data after a JPEG's end (Rule 5 T5-16); empty when there was nothing, and for buffers made from the caller's memory. `LuminanceImage.FromPixels` carries these over.

## Methods

### `BytesPerPixel`

__static__

```csharp
static int BytesPerPixel(PixelFormat format)
```

Gets the bytes per pixel of a format.

**Parameters**

- `format` — The format.

**Returns:** 1, 3 or 4.

### `Create`

__static__

```csharp
static PixelBuffer Create(ReadOnlyMemory<byte> pixels, int width, int height, int stride, PixelFormat format)
```

Wraps pixel memory, checking (with 64-bit arithmetic) that the sizes fit the buffer.

**Parameters**

- `pixels` — The pixel bytes.
- `width` — Width in pixels, at least 1.
- `height` — Height in pixels, at least 1.
- `stride` — Bytes from one row start to the next, at least width × bytes per pixel.
- `format` — The pixel layout.

**Returns:** The buffer. <exception cref="ArgumentOutOfRangeException">A size or the format is out of range.</exception> <exception cref="ArgumentException">The memory is too short for the sizes.</exception>

---

_Source: [`src/Chuvadi.Barcodes/PixelBuffer.cs`](../../../src/Chuvadi.Barcodes/PixelBuffer.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
