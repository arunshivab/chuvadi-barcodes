# RenderLimits

**Record** in `Chuvadi.Barcodes.Rendering` (Rendering)

Safety limits for rendering. `Default` is used unless a caller passes another instance; `ForTrustedInput` lifts them. Single limits are changed with `with`, e.g. `RenderLimits.Default with { MaxPixels = 4_000_000 }`; every value must be 1 or more (the same pattern as `ReadLimits`).

```csharp
public sealed record RenderLimits
```

## Properties

### `Default`

__static__

```csharp
static RenderLimits Default
```

Gets the default limits: at most 16,777,216 output pixels, SVG module size at most 1,000.

### `MaxPixels`

```csharp
long MaxPixels
```

Gets the largest raster output allowed, in pixels. <exception cref="ArgumentOutOfRangeException">The value is less than 1.</exception>

### `MaxSvgModuleSize`

```csharp
int MaxSvgModuleSize
```

Gets the largest SVG module size allowed, in user units. <exception cref="ArgumentOutOfRangeException">The value is less than 1.</exception>

## Methods

### `ForTrustedInput`

__static__

```csharp
static RenderLimits ForTrustedInput() => new(long.MaxValue, int.MaxValue)
```

Returns limits with no cap, for input the caller trusts.

**Returns:** The unlimited instance.

---

_Source: [`src/Chuvadi.Barcodes.Rendering/RenderLimits.cs`](../../../src/Chuvadi.Barcodes.Rendering/RenderLimits.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
