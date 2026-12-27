# PngRenderer

**Class** in `Chuvadi.Barcodes.Rendering` (Rendering)

Renders symbols as 1-bit indexed PNG images with an exact integer module size.

```csharp
public static class PngRenderer
```

## Methods

### `Render`

__static__

```csharp
static byte[] Render(MatrixSymbol symbol, PngRenderOptions? options = null, CancellationToken cancellationToken = default)
```

Renders a symbol.

**Parameters**

- `symbol` — The symbol.
- `options` — Options, or `null` for `PngRenderOptions.Default`.
- `cancellationToken` — Cancels the call.

**Returns:** The PNG file bytes. <exception cref="ArgumentException">An option is invalid.</exception> <exception cref="BarcodeLimitExceededException">The image would pass the pixel limit.</exception>

---

_Source: [`src/Chuvadi.Barcodes.Rendering/PngRenderer.cs`](../../../src/Chuvadi.Barcodes.Rendering/PngRenderer.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
