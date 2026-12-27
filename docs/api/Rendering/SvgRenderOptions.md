# SvgRenderOptions

**Record** in `Chuvadi.Barcodes.Rendering` (Rendering)

Options for `SvgRenderer`. Immutable.

```csharp
public sealed record SvgRenderOptions
```

## Properties

### `Default`

__static__

```csharp
static SvgRenderOptions Default
```

Gets the default options.

### `ModuleSize`

```csharp
int ModuleSize
```

Gets the size of one module in SVG user units (pixels). Default 4.

### `QuietZone`

```csharp
int? QuietZone
```

Gets the quiet zone in modules (0–64), or `null` for the symbol's own (4 for QR Code, 2 for Micro QR). With a smaller value the caller must provide the margin.

### `DarkColor`

```csharp
string DarkColor
```

Gets the dark colour, `#RRGGBB` or `#RRGGBBAA`. Default `#000000`.

### `LightColor`

```csharp
string? LightColor
```

Gets the light colour, `#RRGGBB` or `#RRGGBBAA`, or `null` for a transparent background. Default `#FFFFFF`.

### `Title`

```csharp
string? Title
```

Gets an optional title written as the SVG `&lt;title&gt;` element (XML-escaped). Control characters other than tab, line feed and carriage return are rejected.

### `Limits`

```csharp
RenderLimits Limits
```

Gets the safety limits. Default `RenderLimits.Default`.

---

_Source: [`src/Chuvadi.Barcodes.Rendering/SvgRenderOptions.cs`](../../../src/Chuvadi.Barcodes.Rendering/SvgRenderOptions.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
