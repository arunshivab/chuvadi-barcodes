# SvgRenderer

**Class** in `Chuvadi.Barcodes.Rendering` (Rendering)

Renders symbols as SVG: one path for all dark modules, horizontal runs merged.

```csharp
public static class SvgRenderer
```

## Methods

### `Render`

__static__

```csharp
static string Render(MatrixSymbol symbol, SvgRenderOptions? options = null, CancellationToken cancellationToken = default)
```

Renders a symbol.

**Parameters**

- `symbol` — The symbol.
- `options` — Options, or `null` for `SvgRenderOptions.Default`.
- `cancellationToken` — Cancels the call.

**Returns:** The SVG document. <exception cref="ArgumentException">An option is invalid.</exception> <exception cref="BarcodeLimitExceededException">The module size passes the limit.</exception>

---

_Source: [`src/Chuvadi.Barcodes.Rendering/SvgRenderer.cs`](../../../src/Chuvadi.Barcodes.Rendering/SvgRenderer.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
