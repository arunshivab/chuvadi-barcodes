# PngRenderOptions

**Record** in `Chuvadi.Barcodes.Rendering` (Rendering)

Options for `PngRenderer`. Immutable.

```csharp
public sealed record PngRenderOptions
```

## Properties

### `Default`

__static__

```csharp
static PngRenderOptions Default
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

### `DarkColor`

```csharp
string DarkColor
```

Gets the dark colour, `#RRGGBB` or `#RRGGBBAA`. Default `#000000`.

### `LightColor`

```csharp
string? LightColor
```

Gets the light colour, `#RRGGBB` or `#RRGGBBAA`, or `null` for transparent. Default `#FFFFFF`.

### `Dpi`

```csharp
int? Dpi
```

Gets the resolution written to the pHYs chunk in dots per inch (1–100,000), or `null` to write none.

### `Limits`

```csharp
RenderLimits Limits
```

Gets the safety limits. Default `RenderLimits.Default`.

---

_Source: [`src/Chuvadi.Barcodes.Rendering/PngRenderOptions.cs`](../../../src/Chuvadi.Barcodes.Rendering/PngRenderOptions.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
