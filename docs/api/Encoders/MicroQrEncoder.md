# MicroQrEncoder

**Class** in `Chuvadi.Barcodes.Encoders` (Encoders)

Encodes data as Micro QR Code symbols (M1–M4). Micro QR has no ECI, FNC1 or structured append.

```csharp
public static class MicroQrEncoder
```

## Methods

### `Encode`

__static__

```csharp
static MicroQrSymbol Encode(string text, MicroQrEncodeOptions? options = null, CancellationToken cancellationToken = default)
```

Encodes text.

**Parameters**

- `text` — The text, passed through exactly as given.
- `options` — Options, or `null` for `MicroQrEncodeOptions.Default`.
- `cancellationToken` — Cancels the call.

**Returns:** The symbol. <exception cref="BarcodeEncodingException">The text can't be encoded as asked.</exception> <exception cref="ArgumentException">An option is invalid.</exception>

### `Encode`

__static__

```csharp
static MicroQrSymbol Encode(ReadOnlySpan<byte> data, MicroQrEncodeOptions? options = null, CancellationToken cancellationToken = default)
```

Encodes bytes (byte mode is available in M3 and M4 only).

**Parameters**

- `data` — The bytes.
- `options` — Options, or `null` for `MicroQrEncodeOptions.Default`. `MicroQrEncodeOptions.CharacterSet` must be `QrCharacterSet.Auto`.
- `cancellationToken` — Cancels the call.

**Returns:** The symbol. <exception cref="BarcodeEncodingException">The data can't be encoded as asked.</exception> <exception cref="ArgumentException">An option is invalid.</exception>

### `Encode`

__static__

```csharp
static MicroQrSymbol Encode(IReadOnlyList<QrSegment> segments, MicroQrEncodeOptions? options = null, CancellationToken cancellationToken = default)
```

Encodes explicit segments exactly as given. ECI segments are not allowed.

**Parameters**

- `segments` — The segments, in order.
- `options` — Options, or `null` for `MicroQrEncodeOptions.Default`. `MicroQrEncodeOptions.CharacterSet` must be `QrCharacterSet.Auto`.
- `cancellationToken` — Cancels the call.

**Returns:** The symbol. <exception cref="BarcodeEncodingException">The segments can't be encoded as asked.</exception> <exception cref="ArgumentException">An option or segment is invalid.</exception>

---

_Source: [`src/Chuvadi.Barcodes.Encoders/MicroQrEncoder.cs`](../../../src/Chuvadi.Barcodes.Encoders/MicroQrEncoder.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
