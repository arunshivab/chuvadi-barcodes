using System;

namespace Chuvadi.Barcodes.Imaging;

/// <summary>Thrown when an image file is malformed or uses an unsupported feature.</summary>
public sealed class ImageDecodingException : Exception
{
    /// <summary>Initialises a new instance with a default message.</summary>
    public ImageDecodingException()
        : this("The image could not be read.")
    {
    }

    /// <summary>Initialises a new instance with a message.</summary>
    /// <param name="message">The message.</param>
    public ImageDecodingException(string message)
        : base(message)
    {
        Offset = -1;
    }

    /// <summary>Initialises a new instance with a message and an inner exception.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The inner exception.</param>
    public ImageDecodingException(string message, Exception innerException)
        : base(message, innerException)
    {
        Offset = -1;
    }

    /// <summary>Initialises a new instance with a reason and a file offset.</summary>
    /// <param name="reason">Why reading failed.</param>
    /// <param name="offset">Byte offset in the file where the problem was found, or -1.</param>
    /// <param name="message">The message.</param>
    public ImageDecodingException(ImageDecodingFailure reason, long offset, string message)
        : base(message)
    {
        Reason = reason;
        Offset = offset;
    }

    /// <summary>Gets why reading failed.</summary>
    public ImageDecodingFailure Reason { get; }

    /// <summary>Gets the byte offset in the file where the problem was found, or -1.</summary>
    public long Offset { get; }

    internal static ImageDecodingException At(ImageDecodingFailure reason, long offset, string message) => new(reason, offset, message);
}
