using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Enom.Application.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// The price list: what the account pays Enom for a registration, a transfer in and a renewal of each top level domain.
/// Enom lists the price of the one year period; a longer period is not offered in the list.
/// </summary>
internal sealed class EnomPricingOperations
{
    /// <summary>The currency of the prices; Enom bills its reseller accounts in US dollars.</summary>
    private const string Currency = "USD";

    /// <summary>The one period, in years, Enom's price list is read for.</summary>
    private const int Period = 1;

    /// <summary>The calls to Enom about prices.</summary>
    private readonly IEnomPricingApi _pricing;

    /// <summary>Initializes the operations.</summary>
    /// <param name="pricing">The calls to Enom about prices.</param>
    public EnomPricingOperations(IEnomPricingApi pricing)
    {
        _pricing = pricing;
    }

    /// <summary>Reads the price list of the account.</summary>
    /// <param name="context">The account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>One entry for each top level domain Enom sells in some way, or a refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<ValueResult<IReadOnlyList<RegistrarTldPricing>, RegistrarRefusalReason>> GetTldPricingAsync(
        RegistrarPricingContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryAccount(context.Connection, out var account))
        {
            return EnomResults.Fault<IReadOnlyList<RegistrarTldPricing>>(EnomTargetFault.NotConfigured);
        }

        var answer = await _pricing.GetPricesAsync(account, ct);
        if (!answer.Succeeded(out var prices, out var failure))
        {
            return EnomResults.Failure<IReadOnlyList<RegistrarTldPricing>>(failure);
        }

        IReadOnlyList<RegistrarTldPricing> list = prices
            .Where(price => price.Register is not null || price.Transfer is not null || price.Renew is not null)
            .Select(price => new RegistrarTldPricing(
                price.Tld,
                Currency,
                ForPeriod(price.Register),
                ForPeriod(price.Transfer),
                ForPeriod(price.Renew)))
            .ToList();
        return ValueResult<IReadOnlyList<RegistrarTldPricing>, RegistrarRefusalReason>.Done(list);
    }

    /// <summary>Puts a price under the one period it is read for.</summary>
    /// <param name="price">The price, or <see langword="null"/> when Enom does not sell the product.</param>
    /// <returns>The price by number of years; empty when there is no price.</returns>
    private static IReadOnlyDictionary<int, decimal> ForPeriod(decimal? price)
    {
        return price is { } amount
            ? new Dictionary<int, decimal> { [Period] = amount }
            : new Dictionary<int, decimal>();
    }
}
