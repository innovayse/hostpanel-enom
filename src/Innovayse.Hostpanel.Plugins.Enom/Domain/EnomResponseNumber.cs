using System.Globalization;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// Enom's six digit response number: the first digit is the system that produced it, the second and third the nature of
/// the error and the last three the parameter it is about. Reading the number by those parts, and never reading the
/// text
/// that goes with it, is how the plugin tells one refusal from another: the text can echo what the caller sent.
/// </summary>
/// <param name="Value">The six digit number as Enom sent it.</param>
internal readonly record struct EnomResponseNumber(int Value)
{
    /// <summary>The smallest six digit number.</summary>
    public const int MinValue = 100_000;

    /// <summary>The largest six digit number.</summary>
    public const int MaxValue = 999_999;

    /// <summary>The first contact field parameter: the generic first name.</summary>
    public const int FirstContactField = 1;

    /// <summary>The last contact field parameter: the billing contact e-mail address.</summary>
    public const int LastContactField = 79;

    /// <summary>What the number is divided by to leave the system digit.</summary>
    private const int SystemDivisor = 100_000;

    /// <summary>What the number is divided by to move the error bit to the end.</summary>
    private const int ErrorDivisor = 1_000;

    /// <summary>The modulus that keeps the two digits of the error bit.</summary>
    private const int ErrorModulus = 100;

    /// <summary>The modulus that keeps the three digits of the parameter bit.</summary>
    private const int ParameterModulus = 1_000;

    /// <summary>Gets the system that produced the number: its origin.</summary>
    public EnomResponseSystem Origin => (EnomResponseSystem)(Value / SystemDivisor);

    /// <summary>Gets the nature of the error.</summary>
    public EnomResponseError Error => (EnomResponseError)(Value / ErrorDivisor % ErrorModulus);

    /// <summary>Gets the parameter the error is about, as the raw three digit number.</summary>
    public int ParameterNumber => Value % ParameterModulus;

    /// <summary>
    /// Gets the parameter the error is about; a parameter the plugin does not name is not one of the enum values.
    /// </summary>
    public EnomResponseParameter Parameter => (EnomResponseParameter)ParameterNumber;

    /// <summary>Tells whether the parameter is one of the contact fields.</summary>
    /// <returns><see langword="true"/> when the error is about a field of a contact.</returns>
    public bool IsContactField()
    {
        return ParameterNumber is >= FirstContactField and <= LastContactField;
    }

    /// <summary>Reads a response number from text.</summary>
    /// <param name="text">The text of a response number element.</param>
    /// <param name="number">The number, set when this returns <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when the text is a six digit number.</returns>
    public static bool TryParse(string? text, out EnomResponseNumber number)
    {
        number = default;
        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            || value is < MinValue or > MaxValue)
        {
            return false;
        }

        number = new EnomResponseNumber(value);
        return true;
    }
}
