using System.Globalization;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Enom.Application.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// The list of the domains the account owns, for importing them into the host. The cursor the host passes back is the
/// position in Enom's own list, so a page needs no state kept between calls.
/// </summary>
internal sealed class EnomPortfolioOperations
{
    /// <summary>The position of the first page.</summary>
    private const int FirstStart = 1;

    /// <summary>The calls to Enom about the list of domains.</summary>
    private readonly IEnomPortfolioApi _portfolio;

    /// <summary>Initializes the operations.</summary>
    /// <param name="portfolio">The calls to Enom about the list of domains.</param>
    public EnomPortfolioOperations(IEnomPortfolioApi portfolio)
    {
        _portfolio = portfolio;
    }

    /// <summary>Reads one page of the domains of the account.</summary>
    /// <param name="context">The account and the cursor of the page wanted.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The page, or a refusal for a cursor the plugin did not hand out or a refused account.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<ValueResult<RegistrarDomainPage, RegistrarRefusalReason>> ListDomainsAsync(
        RegistrarDomainListContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryAccount(context.Connection, out var account))
        {
            return EnomResults.Fault<RegistrarDomainPage>(EnomTargetFault.NotConfigured);
        }

        if (!TryStart(context.Cursor, out var start))
        {
            return ValueResult<RegistrarDomainPage, RegistrarRefusalReason>.Refused(RegistrarRefusalReason.Other);
        }

        var answer = await _portfolio.GetDomainsAsync(account, start, ct);
        if (!answer.Succeeded(out var page, out var failure))
        {
            return EnomResults.Failure<RegistrarDomainPage>(failure);
        }

        var domains = page.Domains
            .Select(domain => new RegistrarListedDomain(
                new RegistrarDomain(domain.Name.Full, domain.Name.Full),
                domain.ExpiresAt))
            .ToList();
        var next = page.NextStart?.ToString(CultureInfo.InvariantCulture);
        return ValueResult<RegistrarDomainPage, RegistrarRefusalReason>.Done(new RegistrarDomainPage(domains, next));
    }

    /// <summary>Reads the cursor of a page: the position the page begins at.</summary>
    /// <param name="cursor">The cursor, or <see langword="null"/> for the first page.</param>
    /// <param name="start">The position, counted from one, set when this returns <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when the cursor is none or a positive whole number.</returns>
    private static bool TryStart(string? cursor, out int start)
    {
        if (cursor is null)
        {
            start = FirstStart;
            return true;
        }

        return int.TryParse(cursor, NumberStyles.None, CultureInfo.InvariantCulture, out start) && start >= FirstStart;
    }
}
