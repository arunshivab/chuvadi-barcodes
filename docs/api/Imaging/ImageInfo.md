# ImageInfo

**Record** in `Chuvadi.Barcodes.Imaging` (Imaging)

Header facts about an image file.

```csharp
public sealed record ImageInfo
```

## Remarks

The constructor accepts only values the readers can report (owner review A1-5).

## Constructors

### `ImageInfo(ImageFileFormat format, int width, int height, int exifOrientation, ExifStatus exifStatus)`

Initializes a new instance of the `ImageInfo` class.

**Parameters**

- `format` — The file format.
- `width` — Width in pixels, 1 or more.
- `height` — Height in pixels, 1 or more; 0 only for a JPEG whose height a later DNL marker defines.
- `exifOrientation` — EXIF Orientation 1–8 (1 = as stored).
- `exifStatus` — Whether an EXIF block was present and readable. <exception cref="ArgumentOutOfRangeException">A value is out of range.</exception>

## Properties

### `Format`

```csharp
ImageFileFormat Format
```

Gets the file format.

### `Width`

```csharp
int Width
```

Gets the width in pixels.

### `Height`

```csharp
int Height
```

Gets the height in pixels: 0 for a JPEG whose height is defined later by a DNL marker (T.81 B.2.5); `Read` then gives the real height.

### `ExifOrientation`

```csharp
int ExifOrientation
```

Gets the EXIF Orientation 1–8 (1 = as stored). Pixels are never rotated by the readers.

### `ExifStatus`

```csharp
ExifStatus ExifStatus
```

Gets whether an EXIF block was present and readable.

---

_Source: [`src/Chuvadi.Barcodes.Imaging/ImageInfo.cs`](../../../src/Chuvadi.Barcodes.Imaging/ImageInfo.cs)_
_Generated from XML doc comments. Do not edit; regenerate with `python tools/gen_api_docs.py`._
