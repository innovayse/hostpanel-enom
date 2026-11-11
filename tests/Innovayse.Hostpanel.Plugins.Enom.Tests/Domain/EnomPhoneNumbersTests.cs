using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Domain;

/// <summary>The conversion of phone numbers to Enom's <c>+countrycode.number</c> shape.</summary>
public sealed class EnomPhoneNumbersTests
{
    /// <summary>
    /// International numbers in the usual spellings convert, the country code found from the assigned codes.
    /// </summary>
    /// <param name="phone">The number as the host stores it.</param>
    /// <param name="expected">The number as Enom wants it.</param>
    [Theory]
    [InlineData("+1.5550100", "+1.5550100")]
    [InlineData("+1 (212) 555-0100", "+1.2125550100")]
    [InlineData("+374 10 123456", "+374.10123456")]
    [InlineData("00441234567890", "+44.1234567890")]
    [InlineData("+374.10123456", "+374.10123456")]
    [InlineData("  +7 912 345 67 89 ", "+7.9123456789")]
    public void TryFormat_InternationalNumber_IsConverted(string phone, string expected)
    {
        var formatted = EnomPhoneNumbers.TryFormat(phone, out var number);

        Assert.True(formatted);
        Assert.Equal(expected, number);
    }

    /// <summary>
    /// A national number, letters, an unassigned code and a number that is too short or too long are refused, never
    /// guessed.
    /// </summary>
    /// <param name="phone">The number.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0123456789")]
    [InlineData("+44 123 abc 4567")]
    [InlineData("+999 1234567")]
    [InlineData("+1 123")]
    [InlineData("+1 12345678901234567")]
    [InlineData("+999.1234567")]
    [InlineData("+1.12.34567")]
    public void TryFormat_UnusableNumber_IsRefused(string? phone)
    {
        var formatted = EnomPhoneNumbers.TryFormat(phone, out var number);

        Assert.False(formatted);
        Assert.Null(number);
    }
}
