namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>What Enom reports of a domain the account holds and has registered.</summary>
/// <param name="ExpiresAt">When the registration ends, read as UTC because Enom sends no time zone.</param>
internal sealed record EnomDomainInfo(DateTimeOffset ExpiresAt);
