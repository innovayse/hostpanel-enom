namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

/// <summary>
/// The names of a contact's fields. Enom's reference writes them behind the prefix <c>Registrant</c> both in the
/// commands that set a contact and in the contacts answer, so one set of names serves reading and writing.
/// </summary>
internal static class EnomContactFields
{
    /// <summary>The first name.</summary>
    public const string FirstName = "FirstName";

    /// <summary>The last name.</summary>
    public const string LastName = "LastName";

    /// <summary>The organization.</summary>
    public const string OrganizationName = "OrganizationName";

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
