namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>One page of the list of the domains of the account.</summary>
/// <param name="Domains">
/// The domains of the page the plugin can manage; a name it cannot address (a punycode label) is left out.
/// </param>
/// <param name="NextStart">
/// The position in Enom's list where the next page begins, counted from one, or <see langword="null"/> on the last page.
/// </param>
internal sealed record EnomDomainPage(IReadOnlyList<EnomListedDomain> Domains, int? NextStart);
