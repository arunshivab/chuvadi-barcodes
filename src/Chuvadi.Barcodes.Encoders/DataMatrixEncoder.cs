using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using Chuvadi.Barcodes.Encoders.DataMatrix;

namespace Chuvadi.Barcodes.Encoders;

/// <summary>Encodes data as Data Matrix ECC 200 symbols.</summary>
/// <remarks>Not offered yet, and refused with <see cref="BarcodeEncodingFailure.FeatureNotAllowed"/>: the 144×144 size.</remarks>
public static class DataMatrixEncoder
{
    /// <summary>The most characters or bytes any single symbol can carry: 144 x 144 full of digits, two to a codeword. No encodation packs more.</summary>
    internal const int MaxLength = 3116;

    private const int Utf8Eci = 26;

    /// <summary>Encodes text. The encodations are chosen for the fewest codewords, and the shorter endings a full symbol allows are used when they make it smaller; a tie goes to the encodation listed first in <see cref="DataMatrixSegmentMode"/>, compared character by character. GS1 separators are always written between encodations.</summary>
    /// <param name="text">The text, passed through exactly as given.</param>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="DataMatrixEncodeOptions.Default"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The symbol.</returns>
    /// <exception cref="BarcodeEncodingException">The text can't be encoded as asked.</exception>
    /// <exception cref="ArgumentException">An option is invalid.</exception>
    public static DataMatrixSymbol Encode(string text, DataMatrixEncodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);
        options ??= DataMatrixEncodeOptions.Default;
        Validate(options);
        if (text.Length > MaxLength)
        {
            throw SymbolComposer.TooLong();
        }

        cancellationToken.ThrowIfCancellationRequested();
        int outside = FirstOutsideLatin1(text);
        if (outside >= 0 && options.CharacterSet == DataMatrixCharacterSet.Latin1)
        {
            throw new BarcodeEncodingException(BarcodeEncodingFailure.UnencodableCharacter, outside, $"The character at index {outside} is not in ISO-8859-1.");
        }

        if (outside < 0 && options.CharacterSet != DataMatrixCharacterSet.Utf8)
        {
            return SymbolComposer.FromBytes(Encoding.Latin1.GetBytes(text), -1, options, cancellationToken);
        }

        if (options.Macro != DataMatrixMacro.None || options.ReaderProgramming)
        {
            throw SymbolComposer.EciNotAllowed(-1);
        }

        if (Encoding.UTF8.GetByteCount(text) > MaxLength)
        {
            throw SymbolComposer.TooLong();
        }

        return SymbolComposer.FromBytes(Encoding.UTF8.GetBytes(text), Utf8Eci, options, cancellationToken);
    }

    /// <summary>Encodes bytes. No ECI is written and every byte is carried exactly; any encodation that gives back the same bytes may be used, for the fewest codewords.</summary>
    /// <param name="data">The bytes.</param>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="DataMatrixEncodeOptions.Default"/>. <see cref="DataMatrixEncodeOptions.CharacterSet"/> must be <see cref="DataMatrixCharacterSet.Auto"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The symbol.</returns>
    /// <exception cref="BarcodeEncodingException">The data doesn't fit.</exception>
    /// <exception cref="ArgumentException">An option is invalid.</exception>
    public static DataMatrixSymbol Encode(ReadOnlySpan<byte> data, DataMatrixEncodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        options ??= DataMatrixEncodeOptions.Default;
        Validate(options);
        RequireAutoCharacterSet(options);
        if (data.Length > MaxLength)
        {
            throw SymbolComposer.TooLong();
        }

        cancellationToken.ThrowIfCancellationRequested();
        return SymbolComposer.FromBytes(data, -1, options, cancellationToken);
    }

    /// <summary>Encodes explicit segments as given, in their own encodations. Characters at the end of a segment that its encodation can't finish there are refused, or written in ASCII encodation, as <see cref="DataMatrixEncodeOptions.LeftoverHandling"/> says.</summary>
    /// <param name="segments">The segments, in order.</param>
    /// <param name="options">Options, or <see langword="null"/> for <see cref="DataMatrixEncodeOptions.Default"/>. <see cref="DataMatrixEncodeOptions.CharacterSet"/> must be <see cref="DataMatrixCharacterSet.Auto"/>.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The symbol.</returns>
    /// <exception cref="BarcodeEncodingException">The segments don't fit, leave characters over, or can't be combined with the options.</exception>
    /// <exception cref="ArgumentException">An option or segment is invalid.</exception>
    public static DataMatrixSymbol Encode(IReadOnlyList<DataMatrixSegment> segments, DataMatrixEncodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(segments);
        options ??= DataMatrixEncodeOptions.Default;
        Validate(options);
        RequireAutoCharacterSet(options);
        cancellationToken.ThrowIfCancellationRequested();
        return SymbolComposer.FromSegments(segments, options, cancellationToken);
    }

    // Also rejects lone surrogates, wherever they are.
    private static int FirstOutsideLatin1(string text)
    {
        int first = -1;
        for (int i = 0; i < text.Length; i++)
        {
            if (text[i] <= 0xFF)
            {
                continue;
            }

            first = first < 0 ? i : first;
            if (char.IsSurrogatePair(text, i))
            {
                i++;
            }
            else if (char.IsSurrogate(text[i]))
            {
                throw new BarcodeEncodingException(BarcodeEncodingFailure.LoneSurrogate, i, $"The UTF-16 surrogate at index {i} is not part of a valid pair.");
            }
        }

        return first;
    }

    private static void RequireAutoCharacterSet(DataMatrixEncodeOptions options)
    {
        if (options.CharacterSet != DataMatrixCharacterSet.Auto)
        {
            throw new ArgumentException("CharacterSet applies to text only; it must be Auto for bytes and segments.", nameof(options));
        }
    }

    private static void Validate(DataMatrixEncodeOptions options)
    {
        if (!Enum.IsDefined(options.Shape) || !Enum.IsDefined(options.CharacterSet) || !Enum.IsDefined(options.Fnc1) || !Enum.IsDefined(options.Macro) || !Enum.IsDefined(options.LeftoverHandling))
        {
            throw new ArgumentOutOfRangeException(nameof(options), "Shape, CharacterSet, Fnc1, Macro or LeftoverHandling has an unknown value.");
        }

        if (options.Size is not null && (options.MinSize is not null || options.MaxSize is not null))
        {
            throw new ArgumentException("Size can't be combined with MinSize or MaxSize.", nameof(options));
        }

        if (options.MinSize is not null && options.MaxSize is not null && options.MinSize.DataCodewords > options.MaxSize.DataCodewords)
        {
            throw new ArgumentException("MinSize holds more than MaxSize.", nameof(options));
        }

        int firstPlace = (options.Fnc1 != DataMatrixFnc1Mode.None ? 1 : 0) + (options.Macro != DataMatrixMacro.None ? 1 : 0) + (options.ReaderProgramming ? 1 : 0);
        if (firstPlace > 1)
        {
            throw new ArgumentException("Only one of Fnc1, Macro and ReaderProgramming can be used.", nameof(options));
        }

        if (options.Fnc1 != DataMatrixFnc1Mode.Aim)
        {
            if (options.AimApplicationIndicator is not null)
            {
                throw new ArgumentException("AimApplicationIndicator is only used with Fnc1 = Aim.", nameof(options));
            }
        }
        else if (!IsIndicator(options.AimApplicationIndicator))
        {
            throw new ArgumentException("AimApplicationIndicator must be two digits 00–99 or one ASCII letter.", nameof(options));
        }
    }

    private static bool IsIndicator(string? indicator) => indicator?.Length switch
    {
        1 => char.IsAsciiLetter(indicator[0]),
        2 => char.IsAsciiDigit(indicator[0]) && char.IsAsciiDigit(indicator[1]),
        _ => false,
    };
}
