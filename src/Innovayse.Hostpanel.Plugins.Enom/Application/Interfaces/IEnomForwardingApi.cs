using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;

/// <summary>The calls to Enom about the e-mail forwarding rules of a domain.</summary>
internal interface IEnomForwardingApi
{
    /// <summary>Reads the forwarding service state and every rule of a domain.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The state and the rules.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer<EnomForwarding>> GetForwardingAsync(EnomAccount account, EnomDomainName name, CancellationToken ct);

    /// <summary>Replaces every rule of a domain with a list.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="rules">The complete list of rules the domain should hold.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success or the recognised refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer> SetRulesAsync(
        EnomAccount account,
        EnomDomainName name,
        IReadOnlyList<EnomForwardingRule> rules,
        CancellationToken ct);
}
