# DataMatrixEncoder

**Class** in `Chuvadi.Barcodes.Encoders` (Encoders)

Encodes data as Data Matrix ECC 200 symbols.

```csharp
public static class DataMatrixEncoder
```

## Remarks

Not offered yet, and refused with `BarcodeEncodingFailure.FeatureNotAllowed`: the 144×144 size.

## Methods

### `Encode`

__static__

```csharp
static DataMatrixSymbol Encode(string text, DataMatrixEncodeOptions? options = null, CancellationToken cancellationToken = default)
```

Encodes text. The encodations are chosen for the fewest codewords, and the shorter endings a full symbol allows are used when they make it smaller; a tie goes to the encodation listed first in `DataMatrixSegmentMode`, compared character by character. GS1 separators are always written between encodations.

**Parameters**

- `text` — The text, passed through exactly as given.
- `options` — Options, or `null` for `DataMatrixEncodeOptions.Default`.
- `cancellationToken` — Cancels the call.

**Returns:** The symbol. <exception cref="BarcodeEncodingException">The text can't be encoded as asked.</exception> <exception cref="ArgumentException">An option is invalid.</exception>

### `Encode`

__static__

```csharp
static DataMatrixSymbol Encode(ReadOnlySpan<byte> data, DataMatrixEncodeOptions? options = null, CancellationToken cancellationToken = default)
```

Encodes bytes. No ECI is written and every byte is carried exactly; any encodation that gives back the same bytes may be used, for the fewest codewords.

**Parameters**

- `data` — The bytes.
- `options` — Options, or `null` for `DataMatrixEncodeOptions.Default`. `DataMatrixEncodeOptions.CharacterSet` must be `DataMatrixCharacterSet.Auto`.
- `cancellationToken` — Cancels the call.

**Returns:** The symbol. <exception cref="BarcodeEncodingException">The data doesn't fit.</exception> <exception cref="ArgumentException">An option is invalid.</exception>

### `Encode`

__static__

```csharp
static DataMatrixSymbol Encode(IReadOnlyList<DataMatrixSegment> segments, DataMatrixEncodeOptions? options = null, CancellationToken cancellationToken = default)
```

Encodes explicit segments as given, in their own encodations. Characters at the end of a segment that its encodation can't finish there are refused, or written in ASCII encodation, as `DataMatrixEncodeOptions.LeftoverHandling` says.

**Parameters**

- `segments` — The segments, in order.
- `options` — Options, or `null` for `DataMatrixEncodeOptions.Default`. `DataMatrixEncodeOptions.CharacterSet` must be `DataMatrixCharacterSet.Auto`.
- `cancellationToken` — Cancels the call.

**Returns:** The symbol. <exception cref="BarcodeEncodingException">The segments don't fit, leave characters over, or can't be combined with the options.</exception> <exception cref="ArgumentException">An option or segment is invalid.</exception>

---

_Source: [`src/Chuvadi.Barcodes.Encoders/DataMatrixEncoder.cs`](../../../src/Chuvadi.Barcodes.Encoders/DataMatrixEncoder.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
