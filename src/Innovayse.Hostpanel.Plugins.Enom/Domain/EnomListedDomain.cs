namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>One domain in the list of the account, as Enom lists it.</summary>
/// <param name="Name">The domain name, which the plugin can address in every other call.</param>
/// <param name="ExpiresAt">When the registration ends, as UTC, or <see langword="null"/> when Enom does not say.</param>
internal sealed record EnomListedDomain(EnomDomainName Name, DateTimeOffset? ExpiresAt);
