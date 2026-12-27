namespace Chuvadi.Barcodes;

/// <summary>
/// The symbology identifier a reader reports with its data: a symbology letter and a modifier,
/// written "]" + letter + modifier ("]Q1", "]C1"). Rule 5 A-204, A-208.
/// </summary>
/// <remarks>
/// For QR Code and Micro QR Code the letter is Q and the modifier follows the FNC1 mode: 1 for
/// none, 3 for GS1 (FNC1 in first position), 5 for an AIM application indicator (FNC1 in second
/// position). The modifiers 2, 4 and 6 mark data transmitted with ECI escape sequences; this
/// library's result bytes never carry those escapes, so it reports 1, 3 or 5.
/// </remarks>
/// <param name="Symbology">The symbology letter.</param>
/// <param name="Modifier">The modifier character.</param>
public readonly record struct SymbologyIdentifier(char Symbology, char Modifier)
{
    /// <summary>Returns the identifier as transmitted, for example "]Q1".</summary>
    /// <returns>"]" followed by the symbology letter and the modifier.</returns>
    public override string ToString() => string.Concat("]", Symbology.ToString(), Modifier.ToString());
}
