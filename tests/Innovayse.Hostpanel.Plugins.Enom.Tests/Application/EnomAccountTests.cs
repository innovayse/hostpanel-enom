using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Enom.Application;
using Innovayse.Hostpanel.Plugins.Enom.Tests.Support;
using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Application;

/// <summary>
/// The connection, contacts, privacy and the switches: what is answered for a missing configuration, a missing contact
/// and the privacy service.
/// </summary>
public sealed class EnomAccountTests
{
    /// <summary>
    /// A connection with no account id or no token refuses every operation as access denied and sends nothing.
    /// </summary>
    /// <param name="accountName">The account id.</param>
    /// <param name="apiKey">The API token.</param>
    [Theory]
    [InlineData(null, "token")]
    [InlineData("account", null)]
    [InlineData("  ", "token")]
    [InlineData("account", "")]
    public async Task NotConfigured_RefusesAsAccessDeniedWithoutARequest(string? accountName, string? apiKey)
    {
        var harness = new EnomHarness();
        var connection = new RegistrarConnection(accountName, apiKey, null, null, true);

        var register = await harness.Plugin.RegisterAsync(
            harness.Register("fresh.com") with { Connection = connection },
            CancellationToken.None);
        var lockResult = await harness.Plugin.SetRegistrarLockAsync(
            new RegistrarFlagContext(connection, EnomHarness.Domain("kept.com"), true),
            CancellationToken.None);
        var test = await harness.Plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(connection),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.AccessDenied, register.Reason);
        Assert.Equal(RegistrarRefusalReason.AccessDenied, lockResult.Reason);
        Assert.Equal(PanelConnectionOutcome.NotConfigured, test.Outcome);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>
    /// A reachable Enom that refuses the credentials is an access refusal for an operation, and an unreachable one is
    /// an answer of the test and a throw elsewhere.
    /// </summary>
    [Fact]
    public async Task WrongCredentials_AreAccessDenied()
    {
        var harness = new EnomHarness();
        var wrong = harness.Connection with { ApiKey = "wrong-token" };

        var result = await harness.Plugin.SetAutoRenewAsync(
            new RegistrarFlagContext(wrong, EnomHarness.Domain("kept.com"), true),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.AccessDenied, result.Reason);
    }

    /// <summary>When Enom cannot be reached the connection test answers unreachable instead of throwing.</summary>
    [Fact]
    public async Task TestConnection_Unreachable_IsAnAnswer()
    {
        var harness = new EnomHarness();
        harness.Server.Intercept = _ => new FakeReply(System.Net.HttpStatusCode.ServiceUnavailable, "down");

        var result = await harness.Plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(harness.Connection),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Unreachable, result.Outcome);
        Assert.Null(result.AccountCount);
    }

    /// <summary>
    /// Whatever the host's pipeline throws, an exception of a kind the plugin does not know included, the connection
    /// test answers unreachable instead of throwing.
    /// </summary>
    [Fact]
    public async Task TestConnection_PipelineThrowsAnyException_IsAnAnswer()
    {
        var plugin = new EnomRegistrar(
            new FakePanelTransport(new ThrowingHandler(new InvalidOperationException("address refused"))),
            new ConfigurationBuilder().Build(),
            new RecordingLogger());

        var result = await plugin.TestConnectionAsync(
            new RegistrarTestConnectionContext(new EnomHarness().Connection),
            CancellationToken.None);

        Assert.Equal(PanelConnectionOutcome.Unreachable, result.Outcome);
    }

    /// <summary>
    /// The registrant contact is read in the host's shape, and a domain with no registrant is not found.
    /// </summary>
    [Fact]
    public async Task GetContact_ReadsTheRegistrant()
    {
        var harness = new EnomHarness();
        harness.Server.Hold("none.com");
        await harness.Plugin.RegisterAsync(harness.Register("fresh.com"), CancellationToken.None);

        var found = await harness.Plugin.GetContactAsync(harness.On("fresh.com"), CancellationToken.None);
        var missing = await harness.Plugin.GetContactAsync(harness.On("none.com"), CancellationToken.None);

        var contact = found.Value;
        Assert.NotNull(contact);
        Assert.Equal("Ada", contact.FirstName);
        Assert.Equal("Lovelace", contact.LastName);
        Assert.Equal("+1.5550100", contact.Phone);
        Assert.Equal("US", contact.Country);
        Assert.Equal(PanelOperationOutcome.NotFound, missing.Outcome);
    }

    /// <summary>A contact Enom cannot take is refused as an invalid contact before Enom is asked.</summary>
    [Fact]
    public async Task SetContact_InvalidContact_IsRefusedWithoutARequest()
    {
        var harness = new EnomHarness();
        harness.Server.Hold("kept.com");
        var bad = EnomHarness.Contact with { Country = "United States" };

        var result = await harness.Plugin.SetContactAsync(
            new RegistrarContactContext(harness.Connection, EnomHarness.Domain("kept.com"), bad),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.ContactInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>
    /// A contact with an organization is refused as an invalid contact before Enom is asked, because Enom requires a
    /// job title with an organization and the host's contact has none.
    /// </summary>
    [Fact]
    public async Task SetContact_ContactWithAnOrganization_IsRefusedWithoutARequest()
    {
        var harness = new EnomHarness();
        harness.Server.Hold("kept.com");
        var company = EnomHarness.Contact with { Organization = "Example Ltd" };

        var result = await harness.Plugin.SetContactAsync(
            new RegistrarContactContext(harness.Connection, EnomHarness.Domain("kept.com"), company),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.ContactInvalid, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>The privacy service is bought once, then switched on and off without buying it again.</summary>
    [Fact]
    public async Task SetWhoisPrivacy_BuysOnceThenSwitches()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");

        await harness.Plugin.SetWhoisPrivacyAsync(harness.Flag("kept.com", true), CancellationToken.None);
        await harness.Plugin.SetWhoisPrivacyAsync(harness.Flag("kept.com", false), CancellationToken.None);
        var again = await harness.Plugin.SetWhoisPrivacyAsync(harness.Flag("kept.com", true), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, again.Outcome);
        Assert.True(held.PrivacyEnabled);
        Assert.Equal(1, harness.Server.Count("PurchaseServices"));
        Assert.Equal(1, harness.Server.Count("DisableServices"));
        Assert.Equal(1, harness.Server.Count("EnableServices"));
    }

    /// <summary>
    /// Switching privacy off for a domain that has none is already applied, and privacy for a top level domain without
    /// it is refused.
    /// </summary>
    [Fact]
    public async Task SetWhoisPrivacy_NoSubscriptionOrNotOffered_IsAnswered()
    {
        var harness = new EnomHarness();
        harness.Server.Hold("kept.com");
        harness.Server.Hold("none.com").PrivacyAllowed = false;

        var off = await harness.Plugin.SetWhoisPrivacyAsync(harness.Flag("kept.com", false), CancellationToken.None);
        var notOffered = await harness.Plugin.SetWhoisPrivacyAsync(
            harness.Flag("none.com", true),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, off.Outcome);
        Assert.Equal(RegistrarRefusalReason.Other, notOffered.Reason);
        Assert.Equal(0, harness.Server.Count("PurchaseServices"));
    }

    /// <summary>The lock is sent the way Enom words it: it says whether the domain is unlocked.</summary>
    [Fact]
    public async Task SetRegistrarLock_SendsTheInverseWording()
    {
        var harness = new EnomHarness();
        harness.Server.Hold("kept.com").Locked = false;

        await harness.Plugin.SetRegistrarLockAsync(harness.Flag("kept.com", true), CancellationToken.None);

        var request = Assert.Single(harness.Server.Requests, candidate => candidate.Command == "SetRegLock");
        Assert.Equal("0", request.Query["UnlockRegistrar"]);
        Assert.True(harness.Server.Domains["kept.com"].Locked);
    }

    /// <summary>
    /// A name that is not a domain name is not held by the account, so it is not found, and nothing is sent.
    /// </summary>
    [Fact]
    public async Task InvalidDomainName_IsNotFoundWithoutARequest()
    {
        var harness = new EnomHarness();

        var result = await harness.Plugin.SetAutoRenewAsync(harness.Flag("not a name", true), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, result.Outcome);
        Assert.Empty(harness.Server.Requests);
    }
}
