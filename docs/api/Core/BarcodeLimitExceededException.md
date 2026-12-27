# BarcodeLimitExceededException

**Class** in `Chuvadi.Barcodes` (Core)

Thrown when an input passes one of the configured safety limits.

```csharp
public sealed class BarcodeLimitExceededException : Exception
```

## Constructors

### `BarcodeLimitExceededException()`

Initialises a new instance with a default message.

### `BarcodeLimitExceededException(string message)`

Initialises a new instance with a message.

**Parameters**

- `message` — The message.

### `BarcodeLimitExceededException(string message, Exception innerException)`

Initialises a new instance with a message and an inner exception.

**Parameters**

- `message` — The message.
- `innerException` — The inner exception.

### `BarcodeLimitExceededException(string limitName, long limit, long actual)`

Initialises a new instance for a named limit.

**Parameters**

- `limitName` — The name of the limit, as the property that sets it.
- `limit` — The configured limit.
- `actual` — The value the input needed.

## Properties

### `LimitName`

```csharp
string LimitName
```

Gets the name of the limit that was exceeded, or an empty string.

### `Limit`

```csharp
long Limit
```

Gets the configured limit.

### `Actual`

```csharp
long Actual
```

Gets the value the input needed.

---

_Source: [`src/Chuvadi.Barcodes/BarcodeLimitExceededException.cs`](../../../src/Chuvadi.Barcodes/BarcodeLimitExceededException.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
