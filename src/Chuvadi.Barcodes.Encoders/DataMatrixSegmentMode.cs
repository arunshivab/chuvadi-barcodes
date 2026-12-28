namespace Chuvadi.Barcodes.Encoders;

/// <summary>The kind of a <see cref="DataMatrixSegment"/>.</summary>
public enum DataMatrixSegmentMode
{
    /// <summary>ASCII encodation: any byte; a digit pair takes one codeword, and values above 127 take two.</summary>
    Ascii,

    /// <summary>C40 encodation: best for upper-case letters and digits.</summary>
    C40,

    /// <summary>Text encodation: best for lower-case letters and digits.</summary>
    Text,

    /// <summary>ANSI X12 encodation: upper-case letters, digits, space, <c>*</c>, <c>&gt;</c> and carriage return.</summary>
    X12,

    /// <summary>EDIFACT encodation: characters 32 to 94.</summary>
    Edifact,

    /// <summary>Base 256 encodation: any bytes.</summary>
    Base256,

    /// <summary>An extended channel interpretation, which tells the reader how to read the bytes that follow.</summary>
    Eci,

    /// <summary>A GS1 separator, written as FNC1.</summary>
    Fnc1,
}
