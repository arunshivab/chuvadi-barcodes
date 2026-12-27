# RasterRenderer

**Class** in `Chuvadi.Barcodes.Rendering` (Rendering)

Renders symbols as 8-bit greyscale images (dark 0, light 255).

```csharp
public static class RasterRenderer
```

## Methods

### `Render`

__static__

```csharp
static LuminanceImage Render(MatrixSymbol symbol, RasterRenderOptions? options = null, CancellationToken cancellationToken = default)
```

Renders a symbol.

**Parameters**

- `symbol` — The symbol.
- `options` — Options, or `null` for `RasterRenderOptions.Default`.
- `cancellationToken` — Cancels the call.

**Returns:** The image. <exception cref="ArgumentException">An option is invalid.</exception> <exception cref="BarcodeLimitExceededException">The image would pass the pixel limit.</exception>

---

_Source: [`src/Chuvadi.Barcodes.Rendering/RasterRenderer.cs`](../../../src/Chuvadi.Barcodes.Rendering/RasterRenderer.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
