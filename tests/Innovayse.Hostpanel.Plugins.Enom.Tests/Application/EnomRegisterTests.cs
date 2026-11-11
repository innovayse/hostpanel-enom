using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Application;

/// <summary>
/// Registering, renewing and checking domains: what is refused, what is found, and what is never sent.
/// </summary>
public class EnomRegisterTests
{
    /// <summary>A name that is taken is refused as unavailable and nothing is bought.</summary>
    [Fact]
    public async Task Register_TakenName_IsRefusedWithoutAPurchase()
    {
        var harness = new EnomHarness();
        harness.Server.TakenNames.Add("taken.com");

        var result = await harness.Plugin.RegisterAsync(harness.Register("taken.com"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(RegistrarRefusalReason.DomainUnavailable, result.Reason);
        Assert.Equal(0, harness.Server.Count("purchase"));
    }

    /// <summary>A premium name is not sold at the ordinary price, so it is refused as unavailable.</summary>
    [Fact]
    public async Task Register_PremiumName_IsRefusedWithoutAPurchase()
    {
        var harness = new EnomHarness();

        var result = await harness.Plugin.RegisterAsync(harness.Register("premium.com"), CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.DomainUnavailable, result.Reason);
        Assert.Equal(0, harness.Server.Count("purchase"));
    }

    /// <summary>A reseller balance that is too low is the refusal of insufficient funds.</summary>
    [Fact]
    public async Task Register_NoFunds_IsRefusedAsInsufficientFunds()
    {
        var harness = new EnomHarness { Server = { OutOfFunds = true } };

        var result = await harness.Plugin.RegisterAsync(harness.Register("fresh.com"), CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.InsufficientFunds, result.Reason);
    }

    /// <summary>
    /// A contact Enom cannot take, here a phone number with no country code, is refused before Enom is asked.
    /// </summary>
    [Fact]
    public async Task Register_ContactWithANationalPhone_IsRefusedWithoutAnyRequest()
    {
        var harness = new EnomHarness();
        var context = harness.Register(
            "fresh.com") with { Contact = EnomHarness.Contact with { Phone = "0123456789" } };

        var result = await harness.Plugin.RegisterAsync(context, CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.ContactInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>
    /// A period the top level domain does not sell, and privacy where the top level domain has none, are refused before
    /// the purchase.
    /// </summary>
    [Fact]
    public async Task Register_PeriodOrPrivacyEnomDoesNotSell_IsRefusedBeforeThePurchase()
    {
        var harness = new EnomHarness();

        var tooLong = await harness.Plugin.RegisterAsync(
            harness.Register("fresh.com") with { Years = 6 },
            CancellationToken.None);
        var noPrivacy = await harness.Plugin.RegisterAsync(
            harness.Register("fresh.noprivacy", whoisPrivacy: true),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.Other, tooLong.Reason);
        Assert.Equal(RegistrarRefusalReason.Other, noPrivacy.Reason);
        Assert.Equal(0, harness.Server.Count("purchase"));
    }

    /// <summary>
    /// A domain the account already holds is the earlier attempt: it is not bought again, and its expiry is answered.
    /// </summary>
    [Fact]
    public async Task Register_HeldDomain_IsAlreadyAppliedWithoutAPurchase()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");

        var result = await harness.Plugin.RegisterAsync(harness.Register("Kept.com"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        var order = result.Value;
        Assert.NotNull(order);
        Assert.Equal("kept.com", order.RegistrarRef);
        Assert.Equal(held.Expires, order.ExpiresAt);
        Assert.False(order.RequiresPolling);
        Assert.Equal(0, harness.Server.Count("purchase"));
    }

    /// <summary>The purchase is never queued, locks the domain and sends the contact in Enom's shape.</summary>
    [Fact]
    public async Task Register_SendsARealTimeLockedOrderWithTheContact()
    {
        var harness = new EnomHarness();

        await harness.Plugin.RegisterAsync(harness.Register("fresh.com"), CancellationToken.None);

        var purchase = Assert.Single(harness.Server.Requests, request => request.Command == "Purchase");
        Assert.Equal("0", purchase.Query["AllowQueuing"]);
        Assert.Equal("0", purchase.Query["UnlockRegistrar"]);
        Assert.Equal("2", purchase.Query["NumYears"]);
        Assert.Equal("default", purchase.Query["UseDNS"]);
        Assert.Equal("+1.5550100", purchase.Query["RegistrantPhone"]);
        Assert.Equal("US", purchase.Query["RegistrantCountry"]);
    }

    /// <summary>An order that is not a real time success is not followed: the plugin throws.</summary>
    [Fact]
    public async Task Register_QueuedOrder_Throws()
    {
        var harness = new EnomHarness();
        harness.Server.Intercept = request => request.Command == "Purchase"
            ? new FakeReply(
                System.Net.HttpStatusCode.OK,
                FakeEnomServer.Ok("<OrderStatus>Success</OrderStatus><RRPCode>1300</RRPCode>"))
            : null;

        await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.RegisterAsync(harness.Register("fresh.com"),
            CancellationToken.None));
    }

    /// <summary>
    /// A refusal of the registration that Enom words in a way the plugin does not know is not reported as a refusal:
    /// the plugin throws.
    /// </summary>
    [Fact]
    public async Task Register_UnknownRefusal_Throws()
    {
        var harness = new EnomHarness();
        harness.Server.Intercept = request => request.Command == "Purchase" ? new FakeReply(
            System.Net.HttpStatusCode.OK,
            FakeEnomServer.Fail(299999)) : null;

        await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.RegisterAsync(harness.Register("fresh.com"),
            CancellationToken.None));
    }

    /// <summary>
    /// A renewal is skipped when the expiry is already past the one the host holds plus the years, and sent when it is
    /// not.
    /// </summary>
    [Fact]
    public async Task Renew_ExpiryAlreadyPast_IsAlreadyAppliedAndNotSent()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");
        var current = held.Expires.AddYears(-1);

        var done = await harness.Plugin.RenewAsync(
            new RegistrarRenewContext(harness.Connection, EnomHarness.Domain("kept.com"), 1, current),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, done.Outcome);
        Assert.Equal(0, harness.Server.Count("extend"));
    }

    /// <summary>A renewal with no expiry from the host is carried out and answers the new expiry.</summary>
    [Fact]
    public async Task Renew_NoExpiryFromTheHost_IsCarriedOut()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");

        var result = await harness.Plugin.RenewAsync(
            new RegistrarRenewContext(harness.Connection, EnomHarness.Domain("kept.com"), 2, null),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var order = result.Value;
        Assert.NotNull(order);
        Assert.Equal(held.Expires, order.ExpiresAt);
        Assert.Equal(FakeEnomServer.RegisteredAt.AddYears(3), held.Expires);
    }

    /// <summary>A renewal period outside what Enom allows is refused without a request.</summary>
    [Fact]
    public async Task Renew_YearsOutOfRange_IsRefused()
    {
        var harness = new EnomHarness();
        harness.Server.Hold("kept.com");

        var result = await harness.Plugin.RenewAsync(
            new RegistrarRenewContext(harness.Connection, EnomHarness.Domain("kept.com"), 11, null),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.Other, result.Reason);
        Assert.Equal(0, harness.Server.Count("extend"));
    }

    /// <summary>
    /// An availability check says whether a name is free, and a name Enom cannot be asked about is not available.
    /// </summary>
    [Fact]
    public async Task CheckAvailability_ReadsTheStatus()
    {
        var harness = new EnomHarness();
        harness.Server.TakenNames.Add("taken.com");

        var free = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(harness.Connection, "free.com"),
            CancellationToken.None);
        var taken = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(harness.Connection, "taken.com"),
            CancellationToken.None);
        var premium = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(harness.Connection, "premium.com"),
            CancellationToken.None);
        var invalid = await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(harness.Connection, "not a name"),
            CancellationToken.None);

        Assert.True(Assert.IsType<RegistrarAvailability>(free.Value).IsAvailable);
        Assert.False(Assert.IsType<RegistrarAvailability>(taken.Value).IsAvailable);
        Assert.False(Assert.IsType<RegistrarAvailability>(premium.Value).IsAvailable);
        Assert.False(Assert.IsType<RegistrarAvailability>(invalid.Value).IsAvailable);
    }
}
