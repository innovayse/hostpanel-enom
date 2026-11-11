using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>The account and the domain an operation runs on, once both are known to be usable.</summary>
/// <param name="Account">The reseller account.</param>
/// <param name="Name">The domain name.</param>
internal sealed record EnomTarget(EnomAccount Account, EnomDomainName Name);
