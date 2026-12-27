# PixelFormat

**Enum** in `Chuvadi.Barcodes` (Core)

Layout of one pixel in a `PixelBuffer`.

```csharp
public enum PixelFormat
```

## Values

| Name | Description |
|---|---|
| `Gray8` | One byte: grey, 0 black to 255 white. |
| `Rgb24` | Three bytes: red, green, blue. |
| `Rgba32` | Four bytes: red, green, blue, alpha (255 opaque). |
| `Bgra32` | Four bytes: blue, green, red, alpha (255 opaque). |

---

_Source: [`src/Chuvadi.Barcodes/PixelFormat.cs`](../../../src/Chuvadi.Barcodes/PixelFormat.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
