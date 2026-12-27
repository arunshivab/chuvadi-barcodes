# RasterRenderOptions

**Record** in `Chuvadi.Barcodes.Rendering` (Rendering)

Options for `RasterRenderer`. Immutable.

```csharp
public sealed record RasterRenderOptions
```

## Properties

### `Default`

__static__

```csharp
static RasterRenderOptions Default
```

Gets the default options.

### `ModuleSize`

```csharp
int ModuleSize
```

Gets the size of one module in pixels. Default 4.

### `QuietZone`

```csharp
int? QuietZone
```

Gets the quiet zone in modules (0–64), or `null` for the symbol's own.

### `Limits`

```csharp
RenderLimits Limits
```

Gets the safety limits. Default `RenderLimits.Default`.

---

_Source: [`src/Chuvadi.Barcodes.Rendering/RasterRenderOptions.cs`](../../../src/Chuvadi.Barcodes.Rendering/RasterRenderOptions.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
