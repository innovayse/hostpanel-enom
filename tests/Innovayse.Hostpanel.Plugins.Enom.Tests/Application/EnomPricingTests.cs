using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Application;

/// <summary>The price list: what the account pays for each top level domain, read from Enom's price command.</summary>
public sealed class EnomPricingTests
{
    /// <summary>
    /// The list holds the prices the account pays, not the retail prices, for the one year period, in US dollars.
    /// </summary>
    [Fact]
    public async Task GetTldPricing_ReadsThePricesTheAccountPays()
    {
        var harness = new EnomHarness();
        harness.Server.Prices.Add(new FakeEnomPrice("com", "8.95", "9.50", "8.75"));
        harness.Server.Prices.Add(new FakeEnomPrice("NET", "10.25", "11", "10"));

        var result = await harness.Plugin.GetTldPricingAsync(
            new RegistrarPricingContext(harness.Connection),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var list = Assert.IsAssignableFrom<IReadOnlyList<RegistrarTldPricing>>(result.Value);
        Assert.Equal(new[] { "com", "net" }, list.Select(price => price.Tld).ToArray());
        var com = list[0];
        Assert.Equal("USD", com.Currency);
        Assert.Equal(8.95m, Assert.Single(com.Register).Value);
        Assert.Equal(1, Assert.Single(com.Register).Key);
        Assert.Equal(9.50m, Assert.Single(com.Renew).Value);
        Assert.Equal(8.75m, Assert.Single(com.Transfer).Value);
        Assert.Equal(11m, Assert.Single(list[1].Renew).Value);
    }

    /// <summary>A product Enom does not sell is missing from the list instead of priced at zero.</summary>
    [Fact]
    public async Task GetTldPricing_ProductNotSold_IsMissing()
    {
        var harness = new EnomHarness();
        harness.Server.Prices.Add(new FakeEnomPrice("org", "9.00", "9.50", "0", TransferEnabled: false));

        var result = await harness.Plugin.GetTldPricingAsync(
            new RegistrarPricingContext(harness.Connection),
            CancellationToken.None);

        var list = Assert.IsAssignableFrom<IReadOnlyList<RegistrarTldPricing>>(result.Value);
        var org = Assert.Single(list);
        Assert.Equal(9.00m, Assert.Single(org.Register).Value);
        Assert.Empty(org.Transfer);
    }

    /// <summary>A price Enom writes in a shape the plugin does not know makes it throw instead of guess.</summary>
    [Fact]
    public async Task GetTldPricing_UnreadablePrice_Throws()
    {
        var harness = new EnomHarness();
        harness.Server.Prices.Add(new FakeEnomPrice("com", "cheap", "9.50", "8.75"));

        await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.GetTldPricingAsync(
                new RegistrarPricingContext(harness.Connection),
                CancellationToken.None));
    }

    /// <summary>A connection with no credentials is refused as access denied and sends nothing.</summary>
    [Fact]
    public async Task GetTldPricing_NotConfigured_IsRefusedWithoutARequest()
    {
        var harness = new EnomHarness();
        var connection = new RegistrarConnection(null, null, null, null, true);

        var result = await harness.Plugin.GetTldPricingAsync(
            new RegistrarPricingContext(connection),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.AccessDenied, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }
}
