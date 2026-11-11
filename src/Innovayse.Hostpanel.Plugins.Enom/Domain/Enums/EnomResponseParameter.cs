namespace Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

/// <summary>
/// The parameter an Enom error is about, the last three digits of a response number. Only the parameters the plugin
/// reacts to are listed, with Enom's own numbers; the contact field parameters, which are many, are covered by the
/// range
/// constants of <see cref="EnomResponseNumber"/>.
/// </summary>
internal enum EnomResponseParameter
{
    /// <summary>The error is about no particular parameter.</summary>
    None = 0,

    /// <summary>The registrant contact as a whole.</summary>
    RegistrantContact = 145,

    /// <summary>The second level domain.</summary>
    Sld = 151,

    /// <summary>The top level domain.</summary>
    Tld = 152,

    /// <summary>The domain name.</summary>
    DomainName = 153,

    /// <summary>A name server name.</summary>
    NameServerName = 158,

    /// <summary>A name server IP address.</summary>
    NameServerAddress = 159,

    /// <summary>The host records.</summary>
    HostRecords = 171,

    /// <summary>The authorization answer, the code a transfer is authorized with.</summary>
    AuthorizationAnswer = 185,

    /// <summary>The name of a host record.</summary>
    HostName = 194,

    /// <summary>The address of a host record.</summary>
    HostAddress = 195,

    /// <summary>The domain name id.</summary>
    DomainNameId = 229,

    /// <summary>A contact, generically.</summary>
    ContactGeneric = 232,

    /// <summary>Authorization.</summary>
    Authorization = 258,

    /// <summary>The name servers.</summary>
    NameServers = 285,

    /// <summary>Contact information, generically.</summary>
    ContactInformation = 290,

    /// <summary>The preference of a mail exchanger record.</summary>
    MxPreference = 292,

    /// <summary>The type of a record.</summary>
    RecordType = 293,

    /// <summary>An access control violation raised by a stored procedure.</summary>
    AccessStoredProcedure = 378,

    /// <summary>An access control violation: the access control lock.</summary>
    AccessControlLock = 379,

    /// <summary>An access control violation: the domain is not under the account.</summary>
    DomainNotUnderAccount = 380,

    /// <summary>An access control violation: an escrow hold.</summary>
    AccessEscrowHold = 381,

    /// <summary>An access control violation: an invalid party id.</summary>
    AccessInvalidPartyId = 382,

    /// <summary>An access control violation: an invalid access type.</summary>
    AccessInvalidAccessType = 383,
}
