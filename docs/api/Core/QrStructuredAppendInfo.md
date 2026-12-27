# QrStructuredAppendInfo

**Record** in `Chuvadi.Barcodes` (Core)

The structured-append header of one symbol in a set.

```csharp
public sealed record QrStructuredAppendInfo
```

## Remarks

The constructor accepts only values a structured-append header can hold (owner review A1-5).

## Constructors

### `QrStructuredAppendInfo(int index, int count, int parity)`

Initializes a new instance of the `QrStructuredAppendInfo` class.

**Parameters**

- `index` — Position of this symbol in the set, 0 to `count` − 1.
- `count` — Number of symbols in the set, 1 to 16 (our encoder writes 2 to 16; other encoders may write 1).
- `parity` — Parity byte shared by every symbol of the set, 0 to 255: the XOR of all message bytes. <exception cref="ArgumentOutOfRangeException">A value is out of range.</exception>

## Properties

### `Index`

```csharp
int Index
```

Gets the position of this symbol in the set, starting at 0.

### `Count`

```csharp
int Count
```

Gets the number of symbols in the set.

### `Parity`

```csharp
int Parity
```

Gets the parity byte shared by every symbol of the set.

---

_Source: [`src/Chuvadi.Barcodes/QrStructuredAppendInfo.cs`](../../../src/Chuvadi.Barcodes/QrStructuredAppendInfo.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
