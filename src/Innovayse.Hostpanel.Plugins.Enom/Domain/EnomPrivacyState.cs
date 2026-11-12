namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>The state of Enom's ID Protect service for a domain.</summary>
/// <param name="Allowed"><see langword="true"/> when the top level domain allows the service.</param>
/// <param name="Exists"><see langword="true"/> when the domain has a subscription, switched on or off.</param>
/// <param name="Enabled"><see langword="true"/> when the service is switched on.</param>
internal sealed record EnomPrivacyState(bool Allowed, bool Exists, bool Enabled);
