namespace Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

/// <summary>
/// The final refusals the plugin recognises in an Enom error answer. Anything else Enom can say, a temporary fault or
/// an
/// answer the plugin cannot read, is not a kind: the plugin throws for it. Values start at 1; 0 is not a kind.
/// </summary>
internal enum EnomFailureKind
{
    /// <summary>The login or the API token was not accepted.</summary>
    NotAuthenticated = 1,

    /// <summary>The credentials are valid but may not do this.</summary>
    AccessDenied = 2,

    /// <summary>The reseller balance is too low for the purchase.</summary>
    InsufficientFunds = 3,

    /// <summary>The account holds no such domain.</summary>
    DomainNotHeld = 4,

    /// <summary>Enom does not sell the top level domain.</summary>
    TldNotSupported = 5,

    /// <summary>The domain name is already registered.</summary>
    DomainTaken = 6,

    /// <summary>A nameserver was rejected.</summary>
    NameserverRejected = 7,

    /// <summary>A contact detail was rejected.</summary>
    ContactRejected = 8,

    /// <summary>A host record was rejected.</summary>
    DnsRecordRejected = 9,

    /// <summary>The authorization code of a transfer was rejected.</summary>
    EppRejected = 10,

    /// <summary>
    /// A policy of the registry or of Enom forbids the operation, for example a locked or recently transferred domain.
    /// </summary>
    PolicyViolation = 11,

    /// <summary>
    /// The domain's top level domain does not allow a service the operation needs, such as the privacy service.
    /// </summary>
    ServiceNotOffered = 12,
}
