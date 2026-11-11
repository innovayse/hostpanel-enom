namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

/// <summary>
/// The names of a contact's fields. Enom writes them behind a prefix such as <c>Registrant</c> in requests and in the
/// WHOIS
/// answer, and some answers write them bare; the reader tries both, and the writer sends the prefixed names.
/// </summary>
internal static class EnomContactFields
{
    /// <summary>The first name, as a request writes it.</summary>
    public const string FirstName = "FirstName";

    /// <summary>The first name, as the contact and WHOIS answers write it.</summary>
    public const string FirstNameShort = "FName";

    /// <summary>The last name, as a request writes it.</summary>
    public const string LastName = "LastName";

    /// <summary>The last name, as the contact and WHOIS answers write it.</summary>
    public const string LastNameShort = "LName";

    /// <summary>The organization, as a request writes it.</summary>
    public const string OrganizationName = "OrganizationName";

    /// <summary>The organization, as the WHOIS answer writes it.</summary>
    public const string Organization = "Organization";

    /// <summary>The first address line.</summary>
    public const string Address1 = "Address1";

    /// <summary>The second address line.</summary>
    public const string Address2 = "Address2";

    /// <summary>The city.</summary>
    public const string City = "City";

    /// <summary>The state or province.</summary>
    public const string StateProvince = "StateProvince";

    /// <summary>The postal code.</summary>
    public const string PostalCode = "PostalCode";

    /// <summary>The country.</summary>
    public const string Country = "Country";

    /// <summary>The e-mail address.</summary>
    public const string EmailAddress = "EmailAddress";

    /// <summary>The phone number.</summary>
    public const string Phone = "Phone";
}
