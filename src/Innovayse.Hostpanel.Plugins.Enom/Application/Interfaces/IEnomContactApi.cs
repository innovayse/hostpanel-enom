using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;

/// <summary>The calls to Enom about the contacts and the WHOIS record of a domain.</summary>
internal interface IEnomContactApi
{
    /// <summary>Reads the registrant contact and the privacy service state of a domain.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>What Enom holds.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer<EnomContacts>> GetContactsAsync(EnomAccount account, EnomDomainName name, CancellationToken ct);

    /// <summary>Replaces the registrant contact of a domain.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="registrant">The contact.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success or the recognised refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer> SetRegistrantAsync(
        EnomAccount account,
        EnomDomainName name,
        EnomContactDetails registrant,
        CancellationToken ct);

    /// <summary>Reads the WHOIS record of a domain.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The record.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer<EnomWhois>> GetWhoisAsync(EnomAccount account, EnomDomainName name, CancellationToken ct);
}
