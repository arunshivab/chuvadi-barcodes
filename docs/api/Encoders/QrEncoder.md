# QrEncoder

**Class** in `Chuvadi.Barcodes.Encoders` (Encoders)

Encodes data as QR Code Model 2 symbols.

```csharp
public static class QrEncoder
```

## Methods

### `Encode`

__static__

```csharp
static QrSymbol Encode(string text, QrEncodeOptions? options = null, CancellationToken cancellationToken = default)
```

Encodes text.

**Parameters**

- `text` — The text, passed through exactly as given.
- `options` — Options, or `null` for `QrEncodeOptions.Default`.
- `cancellationToken` — Cancels the call.

**Returns:** The symbol. <exception cref="BarcodeEncodingException">The text can't be encoded as asked.</exception> <exception cref="ArgumentException">An option is invalid.</exception>

### `Encode`

__static__

```csharp
static QrSymbol Encode(ReadOnlySpan<byte> data, QrEncodeOptions? options = null, CancellationToken cancellationToken = default)
```

Encodes bytes. No ECI is written; the bytes are carried exactly.

**Parameters**

- `data` — The bytes.
- `options` — Options, or `null` for `QrEncodeOptions.Default`. `QrEncodeOptions.CharacterSet` must be `QrCharacterSet.Auto`.
- `cancellationToken` — Cancels the call.

**Returns:** The symbol. <exception cref="BarcodeEncodingException">The data doesn't fit.</exception> <exception cref="ArgumentException">An option is invalid.</exception>

### `Encode`

__static__

```csharp
static QrSymbol Encode(IReadOnlyList<QrSegment> segments, QrEncodeOptions? options = null, CancellationToken cancellationToken = default)
```

Encodes explicit segments exactly as given (no re-segmentation).

**Parameters**

- `segments` — The segments, in order.
- `options` — Options, or `null` for `QrEncodeOptions.Default`. `QrEncodeOptions.CharacterSet` must be `QrCharacterSet.Auto`.
- `cancellationToken` — Cancels the call.

**Returns:** The symbol. <exception cref="BarcodeEncodingException">The segments don't fit.</exception> <exception cref="ArgumentException">An option or segment is invalid.</exception>

### `EncodeStructuredAppend`

__static__

```csharp
static IReadOnlyList<QrSymbol> EncodeStructuredAppend(string text, QrStructuredAppendOptions? options = null, CancellationToken cancellationToken = default)
```

Encodes text as a structured-append set of 2 to 16 symbols sharing one version.

**Parameters**

- `text` — The text, passed through exactly as given.
- `options` — Options, or `null` for `QrStructuredAppendOptions.Default`.
- `cancellationToken` — Cancels the call.

**Returns:** The symbols, in index order. <exception cref="BarcodeEncodingException">The text can't be encoded as asked.</exception> <exception cref="ArgumentException">An option is invalid.</exception>

### `EncodeStructuredAppend`

__static__

```csharp
static IReadOnlyList<QrSymbol> EncodeStructuredAppend(ReadOnlySpan<byte> data, QrStructuredAppendOptions? options = null, CancellationToken cancellationToken = default)
```

Encodes bytes as a structured-append set of 2 to 16 symbols sharing one version.

**Parameters**

- `data` — The bytes.
- `options` — Options, or `null` for `QrStructuredAppendOptions.Default`. `QrStructuredAppendOptions.CharacterSet` must be `QrCharacterSet.Auto`.
- `cancellationToken` — Cancels the call.

**Returns:** The symbols, in index order. <exception cref="BarcodeEncodingException">The data can't be encoded as asked.</exception> <exception cref="ArgumentException">An option is invalid.</exception>

---

_Source: [`src/Chuvadi.Barcodes.Encoders/QrEncoder.cs`](../../../src/Chuvadi.Barcodes.Encoders/QrEncoder.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
