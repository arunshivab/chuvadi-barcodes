# QrStructuredAppendAssembler

**Class** in `Chuvadi.Barcodes.Decoders` (Decoders)

Puts structured-append parts back together (Rule 5 B-53).

```csharp
public static class QrStructuredAppendAssembler
```

## Remarks

Parts are grouped by their declared (Count, Parity). Within a group, a part read twice with the same bytes counts once; read with different bytes, its index is a conflict that is reported and left out. Bytes inside a part are never changed, dropped or reordered. The parity is checked as the XOR of every message byte (TRACE §4, U-9). Results without a structured-append header are ignored. Messages come out ordered by parity, then count.

## Methods

### `Assemble`

__static__

```csharp
static IReadOnlyList<AssembledMessage> Assemble(IEnumerable<BarcodeResult> parts, DefaultTextEncoding defaultTextEncoding = DefaultTextEncoding.Utf8IfValid)
```

Assembles every message the parts belong to.

**Parameters**

- `parts` — Results from `BarcodeReader`, from one image or several, in any order.
- `defaultTextEncoding` — How byte data with no ECI becomes text, as in `ReadOptions.DefaultTextEncoding`.

**Returns:** One message per (Count, Parity) group. <exception cref="ArgumentNullException">`parts` is null or holds null.</exception>

---

_Source: [`src/Chuvadi.Barcodes.Decoders/QrStructuredAppendAssembler.cs`](../../../src/Chuvadi.Barcodes.Decoders/QrStructuredAppendAssembler.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
