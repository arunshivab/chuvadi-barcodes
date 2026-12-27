# QrSegment

**Class** in `Chuvadi.Barcodes.Encoders` (Encoders)

One explicit data segment of a QR or Micro QR symbol. Immutable: content is copied when the segment is created.

```csharp
public sealed class QrSegment
```

## Properties

### `Mode`

```csharp
QrSegmentMode Mode
```

Gets the segment kind.

### `Text`

```csharp
string? Text
```

Gets the characters of a numeric, alphanumeric or Kanji segment; `null` for byte and ECI segments.

### `Data`

```csharp
ReadOnlyMemory<byte> Data => _bytes
```

Gets the bytes of a byte segment (a read-only view of the segment's own copy); empty for other kinds.

### `EciAssignment`

```csharp
int EciAssignment
```

Gets the ECI assignment number of an ECI segment; -1 for other kinds.

## Methods

### `Numeric`

__static__

```csharp
static QrSegment Numeric(string digits)
```

Creates a numeric segment.

**Parameters**

- `digits` — One or more ASCII digits 0–9.

**Returns:** The segment. <exception cref="ArgumentException">`digits` is empty or holds a non-digit.</exception>

### `Alphanumeric`

__static__

```csharp
static QrSegment Alphanumeric(string text)
```

Creates an alphanumeric segment.

**Parameters**

- `text` — One or more characters from 0–9, A–Z, space and `$ % * + - . / :`.

**Returns:** The segment. <exception cref="ArgumentException">`text` is empty or holds another character.</exception>

### `Bytes`

__static__

```csharp
static QrSegment Bytes(ReadOnlySpan<byte> data)
```

Creates a byte segment from a copy of `data`.

**Parameters**

- `data` — One or more bytes.

**Returns:** The segment. <exception cref="ArgumentException">`data` is empty.</exception>

### `Kanji`

__static__

```csharp
static QrSegment Kanji(string text)
```

Creates a Kanji segment.

**Parameters**

- `text` — One or more characters whose Shift JIS (code page 932) form is a double-byte code in 0x8140–0x9FFC or 0xE040–0xEBBF.

**Returns:** The segment. <exception cref="ArgumentException">`text` is empty or holds another character.</exception>

### `Eci`

__static__

```csharp
static QrSegment Eci(int assignment)
```

Creates an ECI segment.

**Parameters**

- `assignment` — The ECI assignment number, 0 to 999999.

**Returns:** The segment. <exception cref="ArgumentOutOfRangeException">`assignment` is out of range.</exception>

---

_Source: [`src/Chuvadi.Barcodes.Encoders/QrSegment.cs`](../../../src/Chuvadi.Barcodes.Encoders/QrSegment.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
