# ReadEffort

**Enum** in `Chuvadi.Barcodes.Decoders` (Decoders)

How much work the reader puts into one image (Rule 5 B-82).

```csharp
public enum ReadEffort
```

## Values

| Name | Description |
|---|---|
| `Fast` | One binarisation pass, detection on the downscaled copy only, no inverted or mirrored pass, no camera methods. |
| `Normal` | The default: every standard method, within the limits. When the first local binarisation pass finds no symbol, it looks again on finer blocks (better under blur and uneven light) before the global pass. |
| `Thorough` | Normal, plus the finer-block pass on every image, not only when the first pass found nothing (better under hard shadows, blur and tilt), plus, for images larger than the 4 MP detection size, detection again at full resolution in overlapping tiles, so small codes in large photos are found. It shares Normal's attempt limit (`ReadLimits.MaxSymbolAttempts`), so its worst case is the same; it typically takes 2 times (small images) to 10 times (12 MP photos) as long as Normal. |

---

_Source: [`src/Chuvadi.Barcodes.Decoders/ReadEffort.cs`](../../../src/Chuvadi.Barcodes.Decoders/ReadEffort.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
