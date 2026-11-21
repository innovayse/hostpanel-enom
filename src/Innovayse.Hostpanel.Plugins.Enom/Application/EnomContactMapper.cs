using System.Diagnostics.CodeAnalysis;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>Converts a contact between the host's shape and Enom's, the one place the two meet.</summary>
internal static class EnomContactMapper
{
    /// <summary>The length of a two letter country code.</summary>
    private const int CountryCodeLength = 2;

    /// <summary>Converts the host's contact to Enom's shape.</summary>
    /// <param name="contact">The contact as the host stores it.</param>
    /// <param name="converted">The contact for Enom, set when this returns <see langword="true"/>.</param>
    /// <returns>
    /// <see langword="true"/> when the contact has every detail Enom requires, a two letter country and an
    /// international phone number the plugin can convert, and no organization (Enom requires a job title with an
    /// organization and the host's contact has none); <see langword="false"/> otherwise, which the plugin reports as a
    /// contact refusal without asking Enom.
    /// </returns>
    public static bool TryToEnom(RegistrarContact contact, [NotNullWhen(true)] out EnomContactDetails? converted)
    {
        converted = null;
        var country = contact.Country.Trim();
        string[] required = [contact.FirstName, contact.LastName, contact.Email, contact.Address1, contact.City];
        if (country.Length != CountryCodeLength
            || !country.All(char.IsAsciiLetter)
            || !string.IsNullOrWhiteSpace(contact.Organization)
            || required.Any(string.IsNullOrWhiteSpace)
            || !EnomPhoneNumbers.TryFormat(contact.Phone, out var phone))
        {
            return false;
        }

        converted = new EnomContactDetails(
            contact.FirstName.Trim(),
            contact.LastName.Trim(),
            null,
            contact.Email.Trim(),
            phone,
            contact.Address1.Trim(),
            NullIfBlank(contact.Address2),
            contact.City.Trim(),
            contact.State.Trim(),
            contact.PostalCode.Trim(),
            country.ToUpperInvariant());
        return true;
    }

    /// <summary>Converts the contacts the host sent for the roles besides the registrant to Enom's shape.</summary>
    /// <param name="roles">The contacts of the roles; a role without one is given the registrant.</param>
    /// <param name="registrant">The registrant, already converted.</param>
    /// <param name="converted">The contacts for Enom, set when this returns <see langword="true"/>.</param>
    /// <returns>
    /// <see langword="true"/> when every contact the host sent converts by the rules of a single contact;
    /// <see langword="false"/> when one does not, which the plugin reports as a contact refusal without asking Enom.
    /// </returns>
    public static bool TryToEnom(
        RegistrarRoleContacts roles,
        EnomContactDetails registrant,
        [NotNullWhen(true)] out EnomRoleContacts? converted)
    {
        converted = null;
        if (!TryRole(roles.Technical, registrant, out var tech)
            || !TryRole(roles.Admin, registrant, out var admin)
            || !TryRole(roles.Billing, registrant, out var auxBilling))
        {
            return false;
        }

        converted = new EnomRoleContacts(tech, admin, auxBilling);
        return true;
    }

    /// <summary>Converts the contact of one role, which the host may not have sent.</summary>
    /// <param name="contact">The contact, or <see langword="null"/> when the host sent none.</param>
    /// <param name="registrant">The registrant, who holds a role the host sent no contact for.</param>
    /// <param name="converted">The contact for Enom, set when this returns <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when there is no contact, or it converts.</returns>
    private static bool TryRole(
        RegistrarContact? contact,
        EnomContactDetails registrant,
        [NotNullWhen(true)] out EnomContactDetails? converted)
    {
        converted = registrant;
        return contact is null || TryToEnom(contact, out converted);
    }

    /// <summary>Converts Enom's contact to the host's shape.</summary>
    /// <param name="contact">The contact Enom holds.</param>
    /// <returns>The contact.</returns>
    public static RegistrarContact ToHost(EnomContactDetails contact)
    {
        return new RegistrarContact(
            contact.FirstName,
            contact.LastName,
            contact.Organization,
            contact.Email,
            contact.Phone,
            contact.Address1,
            contact.Address2,
            contact.City,
            contact.State,
            contact.PostalCode,
            contact.Country);
    }

    /// <summary>Turns a blank optional text into no text.</summary>
    /// <param name="text">The text, or <see langword="null"/>.</param>
    /// <returns>The trimmed text, or <see langword="null"/> when it is blank.</returns>
    private static string? NullIfBlank(string? text)
    {
        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }
}
