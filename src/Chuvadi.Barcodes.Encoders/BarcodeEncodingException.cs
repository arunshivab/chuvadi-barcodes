using System;

namespace Chuvadi.Barcodes.Encoders;

/// <summary>Thrown when data cannot be encoded as asked.</summary>
public sealed class BarcodeEncodingException : Exception
{
    /// <summary>Initialises a new instance with a default message.</summary>
    public BarcodeEncodingException()
        : this("The data could not be encoded.")
    {
    }

    /// <summary>Initialises a new instance with a message.</summary>
    /// <param name="message">The message.</param>
    public BarcodeEncodingException(string message)
        : base(message)
    {
        Position = -1;
    }

    /// <summary>Initialises a new instance with a message and an inner exception.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The inner exception.</param>
    public BarcodeEncodingException(string message, Exception innerException)
        : base(message, innerException)
    {
        Position = -1;
    }

    /// <summary>Initialises a new instance with a reason and a position.</summary>
    /// <param name="reason">Why encoding failed.</param>
    /// <param name="position">The UTF-16 index, byte index or segment index concerned, or -1.</param>
    /// <param name="message">The message.</param>
    public BarcodeEncodingException(BarcodeEncodingFailure reason, int position, string message)
        : base(message)
    {
        Reason = reason;
        Position = position;
    }

    /// <summary>Gets why encoding failed.</summary>
    public BarcodeEncodingFailure Reason { get; }

    /// <summary>Gets the UTF-16 index (text), byte index (bytes) or segment index (segments) concerned, or -1 when no single position applies.</summary>
    public int Position { get; }
}
