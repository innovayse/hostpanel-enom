using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// Converts a phone number to the shape Enom requires, <c>+countrycode.number</c> with digits only. Only an
/// international
/// number can be converted: a national number says nothing of its country code, and the plugin does not invent one.
/// </summary>
internal static class EnomPhoneNumbers
{
    /// <summary>The sign an international number begins with.</summary>
    private const char InternationalSign = '+';

    /// <summary>The prefix that stands for the international sign on a dialling pad.</summary>
    private const string InternationalPrefix = "00";

    /// <summary>The separator between the country code and the number in Enom's shape.</summary>
    private const char CodeSeparator = '.';

    /// <summary>The characters people put between groups of digits, which carry no meaning.</summary>
    private static readonly char[] Separators = [' ', '-', '(', ')'];

    /// <summary>The fewest digits after the country code.</summary>
    private const int MinSubscriberDigits = 4;

    /// <summary>The most digits a whole international number has, the country code included.</summary>
    private const int MaxTotalDigits = 15;

    /// <summary>Converts a phone number to Enom's shape.</summary>
    /// <param name="phone">The number as the host stores it.</param>
    /// <param name="formatted">
    /// The number as <c>+countrycode.number</c>, set when this returns <see langword="true"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the number is an international number with an assigned country code and a plausible
    /// length.
    /// </returns>
    public static bool TryFormat(string? phone, [NotNullWhen(true)] out string? formatted)
    {
        formatted = null;
        if (string.IsNullOrWhiteSpace(phone))
        {
            return false;
        }

        var text = phone.Trim();
        string body;
        if (text[0] == InternationalSign)
        {
            body = text[1..];
        }
        else if (text.StartsWith(InternationalPrefix, StringComparison.Ordinal))
        {
            body = text[InternationalPrefix.Length..];
        }
        else
        {
            return false;
        }

        if (!TrySplit(body, out var code, out var subscriber))
        {
            return false;
        }

        if (subscriber.Length < MinSubscriberDigits || code.Length + subscriber.Length > MaxTotalDigits)
        {
            return false;
        }

        formatted = $"{InternationalSign}{code}{CodeSeparator}{subscriber}";
        return true;
    }

    /// <summary>Splits the part of an international number after its sign into the country code and the rest.</summary>
    /// <param name="body">The text after the international sign.</param>
    /// <param name="code">The country code, set when this returns <see langword="true"/>.</param>
    /// <param name="subscriber">
    /// The digits after the country code, set when this returns <see langword="true"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the body is digits, with separators, that begin with an assigned country code.
    /// </returns>
    private static bool TrySplit(
        string body,
        [NotNullWhen(true)] out string? code,
        [NotNullWhen(true)] out string? subscriber)
    {
        code = null;
        subscriber = null;
        var dot = body.IndexOf(CodeSeparator);
        if (dot >= 0)
        {
            // An explicit separator says where the country code ends, so the plugin takes it at its word.
            var explicitCode = body[..dot];
            if (!TryDigits(explicitCode, out var codeDigits) || !EnomCallingCodes.IsAssigned(codeDigits)
                || !TryDigits(body[(dot + 1)..], out var rest))
            {
                return false;
            }

            code = codeDigits;
            subscriber = rest;
            return true;
        }

        if (!TryDigits(body, out var digits) || EnomCallingCodes.PrefixOf(digits) is not { } prefix)
        {
            return false;
        }

        code = prefix;
        subscriber = digits[prefix.Length..];
        return true;
    }

    /// <summary>Collects the digits of a text, skipping the usual group separators.</summary>
    /// <param name="text">The text.</param>
    /// <param name="digits">The digits, set when this returns <see langword="true"/>.</param>
    /// <returns>
    /// <see langword="true"/> when the text holds only digits and separators, and at least one digit.
    /// </returns>
    private static bool TryDigits(string text, [NotNullWhen(true)] out string? digits)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var character in text)
        {
            if (char.IsAsciiDigit(character))
            {
                builder.Append(character);
            }
            else if (Array.IndexOf(Separators, character) < 0)
            {
                digits = null;
                return false;
            }
        }

        digits = builder.ToString();
        return digits.Length > 0;
    }
}
