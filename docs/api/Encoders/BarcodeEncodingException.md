# BarcodeEncodingException

**Class** in `Chuvadi.Barcodes.Encoders` (Encoders)

Thrown when data cannot be encoded as asked.

```csharp
public sealed class BarcodeEncodingException : Exception
```

## Constructors

### `BarcodeEncodingException()`

Initialises a new instance with a default message.

### `BarcodeEncodingException(string message)`

Initialises a new instance with a message.

**Parameters**

- `message` — The message.

### `BarcodeEncodingException(string message, Exception innerException)`

Initialises a new instance with a message and an inner exception.

**Parameters**

- `message` — The message.
- `innerException` — The inner exception.

### `BarcodeEncodingException(BarcodeEncodingFailure reason, int position, string message)`

Initialises a new instance with a reason and a position.

**Parameters**

- `reason` — Why encoding failed.
- `position` — The UTF-16 index, byte index or segment index concerned, or -1.
- `message` — The message.

## Properties

### `Reason`

```csharp
BarcodeEncodingFailure Reason
```

Gets why encoding failed.

### `Position`

```csharp
int Position
```

Gets the UTF-16 index (text), byte index (bytes) or segment index (segments) concerned, or -1 when no single position applies.

---

_Source: [`src/Chuvadi.Barcodes.Encoders/BarcodeEncodingException.cs`](../../../src/Chuvadi.Barcodes.Encoders/BarcodeEncodingException.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
