# BarcodeReader

**Class** in `Chuvadi.Barcodes.Decoders` (Decoders)

Reads QR Code and Micro QR symbols from images.

```csharp
public static class BarcodeReader
```

## Remarks

Pipeline (Rule 5 B-40): luminance → block-threshold binarisation → finder components → bounded grouping → homography sampling → format/version information → Reed–Solomon correction → bit-stream parse. Every stage is bounded by `ReadLimits` and checks the token. No symbol in the image is not an error: the result is an empty list. Thread-safe: all state is per call.

## Methods

### `Read`

__static__

```csharp
static IReadOnlyList<BarcodeResult> Read(LuminanceImage image, ReadOptions? options = null, CancellationToken cancellationToken = default)
```

Reads every symbol in a luminance image.

**Parameters**

- `image` — The image.
- `options` — Options; defaults when null.
- `cancellationToken` — Cancels the read.

**Returns:** The symbols found, top to bottom then left to right by first corner; empty if none. <exception cref="ArgumentNullException">`image` is null.</exception> <exception cref="BarcodeLimitExceededException">The image passes a limit.</exception> <exception cref="OperationCanceledException">The token was cancelled.</exception>

### `Read`

__static__

```csharp
static IReadOnlyList<BarcodeResult> Read(PixelBuffer pixels, ReadOptions? options = null, CancellationToken cancellationToken = default)
```

Reads every symbol in a pixel buffer (converted to luminance first; see `LuminanceImage.FromPixels`).

**Parameters**

- `pixels` — The pixels.
- `options` — Options; defaults when null.
- `cancellationToken` — Cancels the read.

**Returns:** The symbols found; empty if none. <exception cref="ArgumentNullException">`pixels` is null.</exception> <exception cref="BarcodeLimitExceededException">The image passes a limit.</exception> <exception cref="OperationCanceledException">The token was cancelled.</exception>

---

_Source: [`src/Chuvadi.Barcodes.Decoders/BarcodeReader.cs`](../../../src/Chuvadi.Barcodes.Decoders/BarcodeReader.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
