using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;

/// <summary>The calls to Enom about the nameservers of a domain.</summary>
internal interface IEnomNameserverApi
{
    /// <summary>Reads the nameservers of a domain.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The nameservers and whether they are Enom's own.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer<EnomNameservers>> GetNameserversAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct);

    /// <summary>Replaces the nameservers of a domain with a list.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="servers">The complete list of nameserver host names.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success or the recognised refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer> SetNameserversAsync(
        EnomAccount account,
        EnomDomainName name,
        IReadOnlyList<string> servers,
        CancellationToken ct);

    /// <summary>Points a domain at Enom's own nameservers, which makes Enom host its zone.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success or the recognised refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer> UseEnomNameserversAsync(EnomAccount account, EnomDomainName name, CancellationToken ct);
}
