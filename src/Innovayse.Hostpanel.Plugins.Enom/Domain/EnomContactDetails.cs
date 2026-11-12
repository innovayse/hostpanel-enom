using System.Text;
using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// A registrant contact in the shape Enom takes: the phone is already <c>+countrycode.number</c> and the country a two
/// letter code. It is personal data, so the generated <c>ToString</c> prints every member except the country hidden.
/// </summary>
/// <param name="FirstName">The first name.</param>
/// <param name="LastName">The last name.</param>
/// <param name="Organization">The organization, or <see langword="null"/> for a private person.</param>
/// <param name="Email">The e-mail address.</param>
/// <param name="Phone">The phone number as <c>+countrycode.number</c>.</param>
/// <param name="Address1">The first address line.</param>
/// <param name="Address2">The second address line, or <see langword="null"/>.</param>
/// <param name="City">The city.</param>
/// <param name="State">The state or province; empty when the contact has none.</param>
/// <param name="PostalCode">The postal code; empty when the contact has none.</param>
/// <param name="Country">The two letter country code, in upper case.</param>
internal sealed record EnomContactDetails(
    string FirstName,
    string LastName,
    string? Organization,
    string Email,
    string Phone,
    string Address1,
    string? Address2,
    string City,
    string State,
    string PostalCode,
    string Country)
{
    /// <summary>
    /// Tells whether another contact holds the same details. White space at the ends and capitals do not matter, and
    /// the phone is compared by its digits.
    /// </summary>
    /// <param name="other">The contact to compare with.</param>
    /// <returns><see langword="true"/> when every detail is the same.</returns>
    public bool SameAs(EnomContactDetails other)
    {
        return Same(FirstName, other.FirstName)
            && Same(LastName, other.LastName)
            && Same(Organization, other.Organization)
            && Same(Email, other.Email)
            && Same(DigitsOf(Phone), DigitsOf(other.Phone))
            && Same(Address1, other.Address1)
            && Same(Address2, other.Address2)
            && Same(City, other.City)
            && Same(State, other.State)
            && Same(PostalCode, other.PostalCode)
            && Same(Country, other.Country);
    }

    /// <summary>
    /// Prints the record without its personal data, so the generated <c>ToString</c> never reveals it.
    /// </summary>
    /// <param name="builder">The builder the generated <c>ToString</c> is assembling.</param>
    /// <returns>Always <see langword="true"/>: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("FirstName = ").Append(SecretMask.Text);
        builder.Append(", LastName = ").Append(SecretMask.Text);
        builder.Append(", Organization = ").Append(Organization is null ? "null" : SecretMask.Text);
        builder.Append(", Email = ").Append(SecretMask.Text);
        builder.Append(", Phone = ").Append(SecretMask.Text);
        builder.Append(", Address1 = ").Append(SecretMask.Text);
        builder.Append(", Address2 = ").Append(Address2 is null ? "null" : SecretMask.Text);
        builder.Append(", City = ").Append(SecretMask.Text);
        builder.Append(", State = ").Append(SecretMask.Text);
        builder.Append(", PostalCode = ").Append(SecretMask.Text);
        builder.Append(", Country = ").Append(Country);
        return true;
    }

    /// <summary>Compares two optional texts, treating no text and an empty one alike.</summary>
    /// <param name="left">The first text, or <see langword="null"/>.</param>
    /// <param name="right">The second text, or <see langword="null"/>.</param>
    /// <returns>
    /// <see langword="true"/> when they are the same apart from white space at the ends and capitals.
    /// </returns>
    private static bool Same(string? left, string? right)
    {
        return string.Equals(
            left?.Trim() ?? string.Empty,
            right?.Trim() ?? string.Empty,
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Keeps only the digits of a phone number, so two spellings of one number compare equal.</summary>
    /// <param name="phone">The phone number.</param>
    /// <returns>The digits.</returns>
    private static string DigitsOf(string phone)
    {
        return new string(phone.Where(char.IsAsciiDigit).ToArray());
    }
}
