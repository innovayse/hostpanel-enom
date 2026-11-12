using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>Talks to Enom about the prices of the top level domains.</summary>
internal sealed class EnomPricingClient : IEnomPricingApi
{
    /// <summary>Sends the commands.</summary>
    private readonly EnomTransport _transport;

    /// <summary>Initializes the client.</summary>
    /// <param name="transport">Sends the commands.</param>
    public EnomPricingClient(EnomTransport transport)
    {
        _transport = transport;
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<IReadOnlyList<EnomTldPrice>>> GetPricesAsync(
        EnomAccount account,
        CancellationToken ct)
    {
        var envelope = await _transport.SendAsync(account, EnomCommand.PeGetDomainPricing, new EnomQuery(), ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer<IReadOnlyList<EnomTldPrice>>.Failed(kind);
        }

        var prices = new List<EnomTldPrice>();
        var structure = envelope.Body.RequiredSection(EnomElements.PriceStructure);
        foreach (var product in structure.Sections(EnomElements.PriceProduct))
        {
            prices.Add(new EnomTldPrice(
                product.RequiredText(EnomElements.PriceTld).TrimStart('.').ToLowerInvariant(),
                Sold(product, EnomElements.ResellerRegisterPrice, EnomElements.RegisterEnabled),
                Sold(product, EnomElements.ResellerTransferPrice, EnomElements.TransferEnabled),
                Sold(product, EnomElements.ResellerRenewPrice, EnomElements.RenewEnabled)));
        }

        return EnomAnswer<IReadOnlyList<EnomTldPrice>>.Ok(prices);
    }

    /// <summary>Reads the price of one product of a top level domain, when Enom sells it.</summary>
    /// <param name="product">The entry of the top level domain.</param>
    /// <param name="price">The name of the element that holds the price the account pays.</param>
    /// <param name="enabled">The name of the element that says whether the product is sold.</param>
    /// <returns>The price, or <see langword="null"/> when the product is not sold or has no price.</returns>
    private static decimal? Sold(EnomReader product, string price, string enabled)
    {
        return product.Flag(enabled) == true ? product.Amount(price) : null;
    }
}
