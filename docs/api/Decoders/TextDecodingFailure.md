# TextDecodingFailure

**Record** in `Chuvadi.Barcodes.Decoders` (Decoders)

Why a result has no text. `BarcodeResult.Bytes` is always present.

```csharp
public sealed record TextDecodingFailure
```

## Constructors

### `TextDecodingFailure(TextDecodingFailureReason reason, int? offset, int? eci)`

Initializes a new instance of the `TextDecodingFailure` class.

**Parameters**

- `reason` — The reason.
- `offset` — For `TextDecodingFailureReason.InvalidBytes`, the offset of the first invalid byte (required, ≥ 0); otherwise null.
- `eci` — The ECI in force where decoding failed (0–999999), or null for none. <exception cref="ArgumentOutOfRangeException">A value is outside its range, or `offset` is given for a reason that has none, or missing for `TextDecodingFailureReason.InvalidBytes`.</exception>

## Properties

### `Reason`

```csharp
TextDecodingFailureReason Reason
```

Gets the reason.

### `Offset`

```csharp
int? Offset
```

Gets, for `TextDecodingFailureReason.InvalidBytes`, the offset into `BarcodeResult.Bytes` (or `AssembledMessage.Bytes`) of the first invalid byte; otherwise null.

### `Eci`

```csharp
int? Eci
```

Gets the ECI in force where decoding failed, or null for none.

---

_Source: [`src/Chuvadi.Barcodes.Decoders/TextDecodingFailure.cs`](../../../src/Chuvadi.Barcodes.Decoders/TextDecodingFailure.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
