# DataMatrixSegment

**Class** in `Chuvadi.Barcodes.Encoders` (Encoders)

One explicit data segment of a Data Matrix symbol. Immutable: content is copied when the segment is created.

```csharp
public sealed class DataMatrixSegment
```

## Remarks

In a segment's text, each character U+0000 to U+00FF stands for the byte of the same value.

## Properties

### `Mode`

```csharp
DataMatrixSegmentMode Mode
```

Gets the segment kind.

### `Text`

```csharp
string? Text
```

Gets the characters of an ASCII, C40, Text, X12 or EDIFACT segment; `null` for other kinds.

### `Data`

```csharp
ReadOnlyMemory<byte> Data => Mode == DataMatrixSegmentMode.Base256 ? _bytes : ReadOnlyMemory<byte>.Empty
```

Gets the bytes of a Base 256 segment (a read-only view of the segment's own copy); empty for other kinds.

### `EciAssignment`

```csharp
int EciAssignment
```

Gets the ECI assignment number of an ECI segment; -1 for other kinds.

## Methods

### `AsciiMode`

__static__

```csharp
static DataMatrixSegment AsciiMode(string text) => FromText(DataMatrixSegmentMode.Ascii, text)
```

Creates a segment in ASCII encodation. The name is the encodation's, not a character range: 128 to 255 are allowed and take two codewords each. Two digits in a row share one codeword.

**Parameters**

- `text` — One or more characters U+0000 to U+00FF.

**Returns:** The segment. <exception cref="ArgumentException">`text` is empty or holds another character.</exception>

### `C40Mode`

__static__

```csharp
static DataMatrixSegment C40Mode(string text) => FromText(DataMatrixSegmentMode.C40, text)
```

Creates a segment in C40 encodation.

**Parameters**

- `text` — One or more characters U+0000 to U+00FF. Upper-case letters, digits and space are the shortest.

**Returns:** The segment. <exception cref="ArgumentException">`text` is empty or holds another character.</exception>

### `TextMode`

__static__

```csharp
static DataMatrixSegment TextMode(string text) => FromText(DataMatrixSegmentMode.Text, text)
```

Creates a segment in Text encodation.

**Parameters**

- `text` — One or more characters U+0000 to U+00FF. Lower-case letters, digits and space are the shortest.

**Returns:** The segment. <exception cref="ArgumentException">`text` is empty or holds another character.</exception>

### `X12Mode`

__static__

```csharp
static DataMatrixSegment X12Mode(string text) => FromText(DataMatrixSegmentMode.X12, text)
```

Creates a segment in ANSI X12 encodation.

**Parameters**

- `text` — One or more characters from A–Z, 0–9, space, `*`, `&gt;` and carriage return.

**Returns:** The segment. <exception cref="ArgumentException">`text` is empty or holds another character.</exception>

### `EdifactMode`

__static__

```csharp
static DataMatrixSegment EdifactMode(string text) => FromText(DataMatrixSegmentMode.Edifact, text)
```

Creates a segment in EDIFACT encodation.

**Parameters**

- `text` — One or more characters U+0020 (space) to U+005E (`^`).

**Returns:** The segment. <exception cref="ArgumentException">`text` is empty or holds another character.</exception>

### `Base256Mode`

__static__

```csharp
static DataMatrixSegment Base256Mode(ReadOnlySpan<byte> data)
```

Creates a segment in Base 256 encodation from a copy of `data`.

**Parameters**

- `data` — One or more bytes.

**Returns:** The segment. <exception cref="ArgumentException">`data` is empty.</exception>

### `Eci`

__static__

```csharp
static DataMatrixSegment Eci(int assignment)
```

Creates an ECI segment.

**Parameters**

- `assignment` — The ECI assignment number, 0 to 999999.

**Returns:** The segment. <exception cref="ArgumentOutOfRangeException">`assignment` is out of range.</exception>

### `Fnc1`

__static__

```csharp
static DataMatrixSegment Fnc1() => new(DataMatrixSegmentMode.Fnc1, null, [], -1)
```

Creates a GS1 separator, for use between element strings when `DataMatrixEncodeOptions.Fnc1` is `DataMatrixFnc1Mode.Gs1`.

**Returns:** The segment.

---

_Source: [`src/Chuvadi.Barcodes.Encoders/DataMatrixSegment.cs`](../../../src/Chuvadi.Barcodes.Encoders/DataMatrixSegment.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
