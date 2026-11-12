using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;

/// <summary>The calls to Enom that buy, switch on and switch off a value added service of a domain.</summary>
internal interface IEnomServiceApi
{
    /// <summary>Buys the privacy service for a domain for one year, set to renew itself.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success or the recognised refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer> PurchasePrivacyAsync(EnomAccount account, EnomDomainName name, CancellationToken ct);

    /// <summary>Switches on a service the domain already has.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="service">The service.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success or the recognised refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer> EnableAsync(EnomAccount account, EnomDomainName name, EnomService service, CancellationToken ct);

    /// <summary>Switches off a service of the domain.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="service">The service.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success or the recognised refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer> DisableAsync(EnomAccount account, EnomDomainName name, EnomService service, CancellationToken ct);
}
