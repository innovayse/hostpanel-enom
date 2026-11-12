using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;

/// <summary>The calls to Enom about what the account pays for the top level domains it sells.</summary>
internal interface IEnomPricingApi
{
    /// <summary>Reads the price of a registration, a transfer and a renewal for every top level domain.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>One entry for each top level domain, as Enom lists them.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer<IReadOnlyList<EnomTldPrice>>> GetPricesAsync(EnomAccount account, CancellationToken ct);
}
