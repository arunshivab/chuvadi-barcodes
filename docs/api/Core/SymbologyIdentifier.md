# SymbologyIdentifier

**Record** in `Chuvadi.Barcodes` (Core)

The symbology identifier a reader reports with its data: a symbology letter and a modifier, written "]" + letter + modifier ("]Q1", "]C1"). Rule 5 A-204, A-208.

```csharp
public readonly record struct SymbologyIdentifier(char Symbology, char Modifier)
```

## Remarks

For QR Code and Micro QR Code the letter is Q and the modifier follows the FNC1 mode: 1 for none, 3 for GS1 (FNC1 in first position), 5 for an AIM application indicator (FNC1 in second position). The modifiers 2, 4 and 6 mark data transmitted with ECI escape sequences; this library's result bytes never carry those escapes, so it reports 1, 3 or 5.

## Parameters

- `Symbology` — The symbology letter.
- `Modifier` — The modifier character.

## Methods

### `ToString`

```csharp
override string ToString() => string.Concat("]", Symbology.ToString(), Modifier.ToString())
```

Returns the identifier as transmitted, for example "]Q1".

**Returns:** "]" followed by the symbology letter and the modifier.

---

_Source: [`src/Chuvadi.Barcodes/SymbologyIdentifier.cs`](../../../src/Chuvadi.Barcodes/SymbologyIdentifier.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
