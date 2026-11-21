namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>What the plugin asks Enom to register.</summary>
/// <param name="Name">The domain name.</param>
/// <param name="Years">The registration period in years.</param>
/// <param name="AutoRenew"><see langword="true"/> to let Enom renew the domain by itself.</param>
/// <param name="Nameservers">The nameservers to delegate to, or an empty list for Enom's own.</param>
/// <param name="Registrant">The registrant contact.</param>
/// <param name="Roles">The contacts besides the registrant that the host sent.</param>
/// <param name="ExtendedAttributes">
/// The extra fields the registry of the top level domain requires, by name; already checked against what Enom lists.
/// </param>
internal sealed record EnomPurchase(
    EnomDomainName Name,
    int Years,
    bool AutoRenew,
    IReadOnlyList<string> Nameservers,
    EnomContactDetails Registrant,
    EnomRoleContacts Roles,
    IReadOnlyDictionary<string, string> ExtendedAttributes);
