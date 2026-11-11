namespace Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

/// <summary>
/// The value added services of a domain that the plugin switches on and off. Values start at 1; 0 is not a service.
/// </summary>
internal enum EnomService
{
    /// <summary>Enom's ID Protect service, which hides the registrant in the public WHOIS record.</summary>
    WhoisPrivacy = 1,

    /// <summary>Enom's e-mail forwarding service.</summary>
    EmailForwarding = 2,
}
