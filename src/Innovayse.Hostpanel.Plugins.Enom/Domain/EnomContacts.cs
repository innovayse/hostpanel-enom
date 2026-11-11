namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>What Enom holds of the contacts of a domain, as far as the plugin uses it.</summary>
/// <param name="Registrant">
/// The registrant contact, or <see langword="null"/> when Enom holds none for the domain.
/// </param>
/// <param name="Privacy">The state of the privacy service of the domain.</param>
internal sealed record EnomContacts(EnomContactDetails? Registrant, EnomPrivacyState Privacy);
