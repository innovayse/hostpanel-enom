namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>The e-mail forwarding of a domain at Enom.</summary>
/// <param name="Enabled"><see langword="true"/> when the forwarding service is switched on.</param>
/// <param name="Rules">The rules, in the order Enom lists them; empty when there are none.</param>
internal sealed record EnomForwarding(bool Enabled, IReadOnlyList<EnomForwardingRule> Rules);
