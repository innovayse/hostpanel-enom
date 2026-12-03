namespace Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

/// <summary>The Enom reseller API commands this plugin sends. Values start at 1; 0 is not a command.</summary>
internal enum EnomCommand
{
    /// <summary>Checks whether a domain name can be registered.</summary>
    Check = 1,

    /// <summary>Reads the registration status and the expiry of a domain the account holds.</summary>
    GetDomainInfo = 2,

    /// <summary>Registers a domain in real time.</summary>
    Purchase = 3,

    /// <summary>Renews a domain in real time.</summary>
    Extend = 4,

    /// <summary>Reads the nameservers of a domain.</summary>
    GetDns = 5,

    /// <summary>Replaces the nameservers of a domain.</summary>
    ModifyNs = 6,

    /// <summary>Reads the registrar lock of a domain.</summary>
    GetRegLock = 7,

    /// <summary>Sets the registrar lock of a domain.</summary>
    SetRegLock = 8,

    /// <summary>Reads the automatic renewal flag of a domain.</summary>
    GetRenew = 9,

    /// <summary>Sets the automatic renewal flag of a domain.</summary>
    SetRenew = 10,

    /// <summary>Reads the contacts and the privacy service state of a domain.</summary>
    GetContacts = 11,

    /// <summary>Replaces a contact of a domain.</summary>
    Contacts = 12,

    /// <summary>
    /// Reads the account balance and the number of domains; the cheapest call that needs valid credentials.
    /// </summary>
    GetBalance = 14,

    /// <summary>Buys a value added service for a domain.</summary>
    PurchaseServices = 15,

    /// <summary>Switches on a value added service the domain already has.</summary>
    EnableServices = 16,

    /// <summary>Switches off a value added service the domain has.</summary>
    DisableServices = 17,

    /// <summary>Reads the host records of a domain.</summary>
    GetHosts = 18,

    /// <summary>Replaces all host records of a domain.</summary>
    SetHosts = 19,

    /// <summary>Reads the e-mail forwarding rules of a domain.</summary>
    GetForwarding = 20,

    /// <summary>Replaces all e-mail forwarding rules of a domain.</summary>
    Forwarding = 21,

    /// <summary>Creates an order that transfers a domain in.</summary>
    TpCreateOrder = 22,

    /// <summary>Lists the transfer orders of a domain.</summary>
    TpGetOrdersByDomain = 23,

    /// <summary>Cancels a transfer order that the registry has not processed yet.</summary>
    TpCancelOrder = 24,

    /// <summary>
    /// Synchronises the authorization key of a domain with the registry and mails it to the registrant.
    /// </summary>
    SynchAuthInfo = 25,

    /// <summary>Reads whether a domain is registered, still being registered or only hosted.</summary>
    GetRegistrationStatus = 26,

    /// <summary>Reads the prices the account pays for every top level domain.</summary>
    PeGetDomainPricing = 27,

    /// <summary>Reads the extra fields the registry of a top level domain requires with a registration.</summary>
    GetExtAttributes = 28,

    /// <summary>Lists the domains the account owns, a page at a time.</summary>
    GetDomains = 29,
}
