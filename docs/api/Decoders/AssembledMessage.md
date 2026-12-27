# AssembledMessage

**Class** in `Chuvadi.Barcodes.Decoders` (Decoders)

One structured-append message put together from its parts (Rule 5 B-53).

```csharp
public sealed class AssembledMessage
```

## Properties

### `Count`

```csharp
int Count
```

Gets the number of symbols the set declares.

### `Parity`

```csharp
int Parity
```

Gets the parity byte the set declares.

### `Complete`

```csharp
bool Complete => MissingIndexes.Count == 0 && ConflictingIndexes.Count == 0 && ParityMatches
```

Gets whether every part is present, none conflicts, and the parity matches.

### `MissingIndexes`

```csharp
IReadOnlyList<int> MissingIndexes
```

Gets the indexes (0-based) not found among the parts.

### `ConflictingIndexes`

```csharp
IReadOnlyList<int> ConflictingIndexes
```

Gets the indexes read more than once with different content. They're reported, never resolved, and left out of `Bytes`.

### `ParityMatches`

```csharp
bool ParityMatches
```

Gets whether the XOR of `Bytes` equals `Parity` (meaningful only when no part is missing or conflicting).

### `Bytes`

```csharp
ReadOnlyMemory<byte> Bytes => _bytes
```

Gets the payload: each usable part's bytes, unchanged, in index order.

### `Text`

```csharp
string? Text
```

Gets the text of a message with every part present and none conflicting, decoded across the parts as one stream; otherwise null.

### `TextError`

```csharp
TextDecodingFailure? TextError
```

Gets why `Text` is null for a message whose parts are all present; null otherwise.

### `TextSource`

```csharp
TextSource TextSource
```

Gets where the text interpretation came from (see `BarcodeResult.TextSource`).

### `Parts`

```csharp
IReadOnlyList<BarcodeResult> Parts
```

Gets the parts used, in index order (one per index; conflicting indexes left out).

---

_Source: [`src/Chuvadi.Barcodes.Decoders/AssembledMessage.cs`](../../../src/Chuvadi.Barcodes.Decoders/AssembledMessage.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
