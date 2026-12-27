using System;

namespace Chuvadi.Barcodes;

/// <summary>Thrown when an input passes one of the configured safety limits.</summary>
public sealed class BarcodeLimitExceededException : Exception
{
    /// <summary>Initialises a new instance with a default message.</summary>
    public BarcodeLimitExceededException()
        : this("A configured limit was exceeded.")
    {
    }

    /// <summary>Initialises a new instance with a message.</summary>
    /// <param name="message">The message.</param>
    public BarcodeLimitExceededException(string message)
        : base(message)
    {
        LimitName = string.Empty;
    }

    /// <summary>Initialises a new instance with a message and an inner exception.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The inner exception.</param>
    public BarcodeLimitExceededException(string message, Exception innerException)
        : base(message, innerException)
    {
        LimitName = string.Empty;
    }

    /// <summary>Initialises a new instance for a named limit.</summary>
    /// <param name="limitName">The name of the limit, as the property that sets it.</param>
    /// <param name="limit">The configured limit.</param>
    /// <param name="actual">The value the input needed.</param>
    public BarcodeLimitExceededException(string limitName, long limit, long actual)
        : base($"{limitName} is {limit}, but the input needs {actual}.")
    {
        ArgumentNullException.ThrowIfNull(limitName);
        LimitName = limitName;
        Limit = limit;
        Actual = actual;
    }

    /// <summary>Gets the name of the limit that was exceeded, or an empty string.</summary>
    public string LimitName { get; }

    /// <summary>Gets the configured limit.</summary>
    public long Limit { get; }

    /// <summary>Gets the value the input needed.</summary>
    public long Actual { get; }
}
