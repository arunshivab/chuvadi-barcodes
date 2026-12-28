using System.Collections.Generic;

namespace Chuvadi.Barcodes.Encoders;

/// <summary>An encoded Data Matrix symbol.</summary>
public sealed class DataMatrixSymbol : MatrixSymbol
{
    internal DataMatrixSymbol(BitMatrix matrix, DataMatrixSize size, DataMatrixEncodeOptions options, IReadOnlyList<DataMatrixSegment> segments)
        : base(BarcodeFormat.DataMatrix, matrix, 1)
    {
        Size = size;
        Fnc1 = options.Fnc1;
        Macro = options.Macro;
        ReaderProgramming = options.ReaderProgramming;
        Segments = segments;
    }

    /// <summary>Gets the size encoded. The matrix is <see cref="DataMatrixSize.Columns"/> wide and <see cref="DataMatrixSize.Rows"/> high.</summary>
    public DataMatrixSize Size { get; }

    /// <summary>Gets the segments actually encoded, in order, ECI and GS1 separators included. The FNC1 mode, macro and reader-programming marks are not segments; the properties below report them.</summary>
    public IReadOnlyList<DataMatrixSegment> Segments { get; }

    /// <summary>Gets the FNC1 mode encoded.</summary>
    public DataMatrixFnc1Mode Fnc1 { get; }

    /// <summary>Gets the macro encoded.</summary>
    public DataMatrixMacro Macro { get; }

    /// <summary>Gets whether the symbol is marked as reader programming.</summary>
    public bool ReaderProgramming { get; }
}
