# ImageDecodingException

**Class** in `Chuvadi.Barcodes.Imaging` (Imaging)

Thrown when an image file is malformed or uses an unsupported feature.

```csharp
public sealed class ImageDecodingException : Exception
```

## Constructors

### `ImageDecodingException()`

Initialises a new instance with a default message.

### `ImageDecodingException(string message)`

Initialises a new instance with a message.

**Parameters**

- `message` — The message.

### `ImageDecodingException(string message, Exception innerException)`

Initialises a new instance with a message and an inner exception.

**Parameters**

- `message` — The message.
- `innerException` — The inner exception.

### `ImageDecodingException(ImageDecodingFailure reason, long offset, string message)`

Initialises a new instance with a reason and a file offset.

**Parameters**

- `reason` — Why reading failed.
- `offset` — Byte offset in the file where the problem was found, or -1.
- `message` — The message.

## Properties

### `Reason`

```csharp
ImageDecodingFailure Reason
```

Gets why reading failed.

### `Offset`

```csharp
long Offset
```

Gets the byte offset in the file where the problem was found, or -1.

---

_Source: [`src/Chuvadi.Barcodes.Imaging/ImageDecodingException.cs`](../../../src/Chuvadi.Barcodes.Imaging/ImageDecodingException.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
