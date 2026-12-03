using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;

/// <summary>The calls to Enom about the list of the domains an account holds.</summary>
internal interface IEnomPortfolioApi
{
    /// <summary>Reads one page of the domains the account owns.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="start">The position in Enom's list the page begins at, counted from one.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The page.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer<EnomDomainPage>> GetDomainsAsync(EnomAccount account, int start, CancellationToken ct);
}
