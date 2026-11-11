namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>The nameservers a domain delegates to.</summary>
/// <param name="UsesEnomDns">
/// <see langword="true"/> when the domain uses Enom's own nameservers, which is what makes Enom host its zone.
/// </param>
/// <param name="Servers">The nameserver host names in the order Enom lists them, in lower case.</param>
internal sealed record EnomNameservers(bool UsesEnomDns, IReadOnlyList<string> Servers);
