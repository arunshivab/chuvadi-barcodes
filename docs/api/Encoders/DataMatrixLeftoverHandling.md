# DataMatrixLeftoverHandling

**Enum** in `Chuvadi.Barcodes.Encoders` (Encoders)

What `DataMatrixEncoder` does with leftovers: characters at the end of an explicit segment that its encodation can't finish there. C40, Text and X12 pack their values in threes, for example.

```csharp
public enum DataMatrixLeftoverHandling
```

## Values

| Name | Description |
|---|---|
| `Throw` | Refuses the segments with `BarcodeEncodingFailure.InvalidSegmentContent`. Nothing is drawn. |
| `WriteInAscii` | Writes the leftovers in ASCII encodation, as a segment of their own in `DataMatrixSymbol.Segments`. The data is unchanged. |

---

_Source: [`src/Chuvadi.Barcodes.Encoders/DataMatrixLeftoverHandling.cs`](../../../src/Chuvadi.Barcodes.Encoders/DataMatrixLeftoverHandling.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
