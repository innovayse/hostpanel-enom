namespace Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

/// <summary>
/// How far the registration of a domain name has come in the account, as Enom's registration status command words it.
/// Values start at 1; 0 is not a status.
/// </summary>
internal enum EnomRegistrationStatus
{
    /// <summary>The account has neither a registration nor an order for the name.</summary>
    None = 1,

    /// <summary>An order for the name is accepted and the registration is not finished.</summary>
    Processing = 2,

    /// <summary>The name is registered in the account.</summary>
    Registered = 3,

    /// <summary>The name is only hosted by Enom, registered elsewhere.</summary>
    Hosted = 4,
}
