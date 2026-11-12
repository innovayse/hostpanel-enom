namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// The state of an on or off setting of a domain, such as the registrar lock or the automatic renewal.
/// </summary>
/// <param name="Enabled"><see langword="true"/> when the setting is on.</param>
internal sealed record EnomFlag(bool Enabled);
