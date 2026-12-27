# DecodedSegment

**Class** in `Chuvadi.Barcodes.Decoders` (Decoders)

One data segment exactly as stored in the symbol.

```csharp
public sealed class DecodedSegment
```

## Properties

### `Mode`

```csharp
DecodedSegmentMode Mode
```

Gets the mode.

### `Eci`

```csharp
int? Eci => RawEci >= 0 ? RawEci : null
```

Gets the ECI in force for this segment, or null for none.

### `CharacterCount`

```csharp
int CharacterCount
```

Gets the character count stored in the symbol (Kanji: characters, i.e. byte pairs).

### `Bytes`

```csharp
ReadOnlyMemory<byte> Bytes => _bytes
```

Gets the segment's bytes: byte mode as stored; numeric and alphanumeric as their ASCII characters (GS1: '%' as 0x1D and "%%" as '%'); Kanji as the two Shift JIS bytes of each character.

---

_Source: [`src/Chuvadi.Barcodes.Decoders/DecodedSegment.cs`](../../../src/Chuvadi.Barcodes.Decoders/DecodedSegment.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
