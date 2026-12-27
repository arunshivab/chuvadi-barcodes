using System;

namespace Chuvadi.Barcodes.Imaging;

/// <summary>Header facts about an image file.</summary>
/// <remarks>The constructor accepts only values the readers can report (owner review A1-5).</remarks>
public sealed record ImageInfo
{
    /// <summary>Initializes a new instance of the <see cref="ImageInfo"/> class.</summary>
    /// <param name="format">The file format.</param>
    /// <param name="width">Width in pixels, 1 or more.</param>
    /// <param name="height">Height in pixels, 1 or more; 0 only for a JPEG whose height a later DNL marker defines.</param>
    /// <param name="exifOrientation">EXIF Orientation 1–8 (1 = as stored).</param>
    /// <param name="exifStatus">Whether an EXIF block was present and readable.</param>
    /// <exception cref="ArgumentOutOfRangeException">A value is out of range.</exception>
    public ImageInfo(ImageFileFormat format, int width, int height, int exifOrientation, ExifStatus exifStatus)
    {
        if (!Enum.IsDefined(format))
        {
            throw new ArgumentOutOfRangeException(nameof(format), format, "Unknown image format.");
        }

        if (!Enum.IsDefined(exifStatus))
        {
            throw new ArgumentOutOfRangeException(nameof(exifStatus), exifStatus, "Unknown EXIF status.");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(height);
        if (height == 0 && format != ImageFileFormat.Jpeg)
        {
            throw new ArgumentOutOfRangeException(nameof(height), height, "Only a JPEG with a DNL marker has height 0 in its header.");
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(exifOrientation, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(exifOrientation, 8);
        Format = format;
        Width = width;
        Height = height;
        ExifOrientation = exifOrientation;
        ExifStatus = exifStatus;
    }

    /// <summary>Gets the file format.</summary>
    public ImageFileFormat Format { get; }

    /// <summary>Gets the width in pixels.</summary>
    public int Width { get; }

    /// <summary>Gets the height in pixels: 0 for a JPEG whose height is defined later by a DNL marker (T.81 B.2.5); <c>Read</c> then gives the real height.</summary>
    public int Height { get; }

    /// <summary>Gets the EXIF Orientation 1–8 (1 = as stored). Pixels are never rotated by the readers.</summary>
    public int ExifOrientation { get; }

    /// <summary>Gets whether an EXIF block was present and readable.</summary>
    public ExifStatus ExifStatus { get; }
}
