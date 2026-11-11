using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Application;

/// <summary>
/// The promises of the registrar contract, checked with the SDK's own <see cref="RegistrarContract"/> helper against
/// the
/// real plugin and a stateful fake Enom: every retry ends in the same state and answers a success, reads answer values,
/// an
/// unknown domain is not found, and no result prints a secret.
/// </summary>
public class EnomRegistrarContractTests
{
    /// <summary>
    /// A registration repeated after a lost answer finds the domain and neither buys it again nor loses the privacy it
    /// asked for.
    /// </summary>
    [Fact]
    public async Task Register_Repeated_AnswersAlreadyAppliedWithTheSameReference()
    {
        var harness = new EnomHarness();

        var first = await RegistrarContract.AssertRegisterIsIdempotentAsync(
            harness.Plugin,
            harness.Register("new-one.com", whoisPrivacy: true));

        var order = first.Value;
        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.NotNull(order);
        Assert.Equal("new-one.com", order.RegistrarRef);
        Assert.Equal(1, harness.Server.Count("purchase"));
        Assert.True(harness.Server.Domains["new-one.com"].PrivacyEnabled);
        Assert.Equal(1, harness.Server.Count("purchaseservices"));
    }

    /// <summary>A transfer repeated after a lost answer finds the order under way and starts no second one.</summary>
    [Fact]
    public async Task Transfer_Repeated_FindsTheOrderUnderWay()
    {
        var harness = new EnomHarness();
        var context = new RegistrarTransferContext(
            harness.Connection,
            "moved.com",
            "valid-code",
            false,
            EnomHarness.Contact);

        var first = await RegistrarContract.AssertTransferIsIdempotentAsync(harness.Plugin, context);

        var order = first.Value;
        Assert.NotNull(order);
        Assert.True(order.RequiresPolling);
        Assert.Single(harness.Server.TransferOrders);
        RegistrarContract.AssertHidesSecrets(context, FakeEnomServer.Token, FakeEnomServer.Uid, "valid-code");
    }

    /// <summary>A renewal repeated after a lost answer is recognised by the expiry and does not renew twice.</summary>
    [Fact]
    public async Task Renew_Repeated_RenewsOnce()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");
        var context = new RegistrarRenewContext(harness.Connection, EnomHarness.Domain("kept.com"), 1, held.Expires);

        await RegistrarContract.AssertRenewIsIdempotentAsync(harness.Plugin, context);

        Assert.Equal(1, harness.Server.Count("extend"));
        Assert.Equal(FakeEnomServer.RegisteredAt.AddYears(2), held.Expires);
    }

    /// <summary>The nameserver, switch, lock and contact changes are all idempotent.</summary>
    [Fact]
    public async Task Switches_Repeated_AreSuccesses()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");
        var domain = EnomHarness.Domain("kept.com");

        await RegistrarContract.AssertSetNameserversIsIdempotentAsync(
            harness.Plugin,
            new RegistrarNameserversContext(harness.Connection, domain, ["ns1.example.test", "ns2.example.test"]));
        await RegistrarContract.AssertSetAutoRenewIsIdempotentAsync(harness.Plugin, harness.Flag("kept.com", true));
        await RegistrarContract.AssertSetRegistrarLockIsIdempotentAsync(
            harness.Plugin,
            harness.Flag("kept.com", false));
        await RegistrarContract.AssertSetWhoisPrivacyIsIdempotentAsync(harness.Plugin, harness.Flag("kept.com", true));
        await RegistrarContract.AssertSetContactIsIdempotentAsync(
            harness.Plugin,
            new RegistrarContactContext(harness.Connection, domain, EnomHarness.Contact));

        Assert.Equal(new[] { "ns1.example.test", "ns2.example.test" }, held.Nameservers);
        Assert.True(held.AutoRenew);
        Assert.False(held.Locked);
        Assert.True(held.PrivacyEnabled);
        Assert.Equal(1, harness.Server.Count("setrenew"));
        Assert.Equal(1, harness.Server.Count("modifyns"));
        Assert.Equal(1, harness.Server.Count("contacts"));
    }

    /// <summary>
    /// Adding, updating and deleting a DNS record are idempotent, and a record that is already gone is already applied.
    /// </summary>
    [Fact]
    public async Task DnsRecords_Repeated_AreSuccesses()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");
        var domain = EnomHarness.Domain("kept.com");
        var added = new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "www", "192.0.2.1", 300, null);
        var changed = added with { Value = "192.0.2.2" };

        await RegistrarContract.AssertAddDnsRecordIsIdempotentAsync(
            harness.Plugin,
            new RegistrarDnsRecordContext(harness.Connection, domain, added));
        await RegistrarContract.AssertUpdateDnsRecordIsIdempotentAsync(
            harness.Plugin,
            new RegistrarDnsRecordUpdateContext(harness.Connection, domain, added, changed));
        Assert.Equal(new[] { ("A", "www", "192.0.2.2", (int?)null) }, held.Hosts);

        await RegistrarContract.AssertDeleteDnsRecordIsIdempotentAsync(
            harness.Plugin,
            new RegistrarDnsRecordRemovalContext(harness.Connection, domain, changed));
        Assert.Empty(held.Hosts);
    }

    /// <summary>The e-mail forwarding switch and rules are idempotent.</summary>
    [Fact]
    public async Task Forwarding_Repeated_AreSuccesses()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");
        var domain = EnomHarness.Domain("kept.com");
        var rule = new RegistrarEmailForwardingRule("info@kept.com", "owner@example.test");

        await RegistrarContract.AssertSetEmailForwardingIsIdempotentAsync(
            harness.Plugin,
            harness.Flag("kept.com", true));
        await RegistrarContract.AssertAddEmailForwardingRuleIsIdempotentAsync(
            harness.Plugin,
            new RegistrarEmailForwardingRuleContext(harness.Connection, domain, rule));
        await RegistrarContract.AssertUpdateEmailForwardingRuleIsIdempotentAsync(
            harness.Plugin,
            new RegistrarEmailForwardingRuleContext(
                harness.Connection,
                domain,
                rule with { Destination = "new@example.test" }));
        Assert.Equal(new[] { ("info", "new@example.test") }, held.Rules);

        await RegistrarContract.AssertDeleteEmailForwardingRuleIsIdempotentAsync(
            harness.Plugin,
            new RegistrarEmailForwardingRemovalContext(harness.Connection, domain, "info@kept.com"));
        Assert.Empty(held.Rules);
        Assert.True(held.ForwardingEnabled);
    }

    /// <summary>
    /// The DNS management switch, the outgoing transfer preparation and the transfer cancel are idempotent.
    /// </summary>
    [Fact]
    public async Task TransferAndDnsManagement_Repeated_AreSuccesses()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");
        held.UsesEnomDns = false;
        harness.Server.TransferOrders.Add(
            new FakeEnomTransferOrder { Id = 1, Domain = "moving.com", Status = EnomTransferStatus.Processing });

        await RegistrarContract.AssertSetDnsManagementIsIdempotentAsync(harness.Plugin, harness.Flag("kept.com", true));
        await RegistrarContract.AssertInitiateOutgoingTransferIsIdempotentAsync(harness.Plugin, harness.On("kept.com"));
        await RegistrarContract.AssertCancelTransferIsIdempotentAsync(harness.Plugin, harness.On("moving.com"));

        Assert.True(held.UsesEnomDns);
        Assert.False(held.Locked);
        Assert.Equal(3, held.AuthorizationMails);
    }

    /// <summary>
    /// Every read answers a value for a domain the account holds, and the WHOIS lookup answers its record.
    /// </summary>
    [Fact]
    public async Task Reads_OnAHeldDomain_AnswerValues()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("known.com");
        held.Registrant["FirstName"] = "Ada";
        held.Registrant["LastName"] = "Lovelace";
        held.Registrant["EmailAddress"] = "ada@example.test";

        await RegistrarContract.AssertReadsAnswerValuesAsync(harness.Plugin, harness.On("known.com"));
        await RegistrarContract.AssertWhoisAnswersAsync(
            harness.Plugin,
            new RegistrarWhoisContext(harness.Connection, "known.com"));
    }

    /// <summary>A domain the account does not hold is not found by every operation, none of which throws.</summary>
    [Fact]
    public async Task UnknownDomain_IsNotFoundEverywhere()
    {
        var harness = new EnomHarness();

        await RegistrarContract.AssertUnknownDomainIsNotFoundAsync(harness.Plugin, harness.On("missing.com"));
    }

    /// <summary>The connection test answers for good credentials and for refused ones instead of throwing.</summary>
    [Fact]
    public async Task TestConnection_Answers()
    {
        var harness = new EnomHarness();
        harness.Server.Hold("one.com");
        harness.Server.Hold("two.com");

        var connected = await RegistrarContract.AssertTestConnectionAnswersAsync(
            harness.Plugin,
            new RegistrarTestConnectionContext(harness.Connection));
        var refused = await RegistrarContract.AssertTestConnectionAnswersAsync(
            harness.Plugin,
            new RegistrarTestConnectionContext(harness.Connection with { ApiKey = "wrong-token" }));

        Assert.Equal(PanelConnectionOutcome.Connected, connected.Outcome);
        Assert.Equal(2, connected.AccountCount);
        Assert.Equal(PanelConnectionOutcome.AuthenticationFailed, refused.Outcome);
    }

    /// <summary>No result of the plugin prints a secret or a contact detail.</summary>
    [Fact]
    public async Task Results_NeverPrintSecrets()
    {
        var harness = new EnomHarness();
        var registered = await harness.Plugin.RegisterAsync(harness.Register("new-one.com"), CancellationToken.None);
        var contact = await harness.Plugin.GetContactAsync(harness.On("new-one.com"), CancellationToken.None);

        RegistrarContract.AssertHidesSecrets(registered, FakeEnomServer.Token, FakeEnomServer.Uid);
        RegistrarContract.AssertHidesSecrets(
            contact,
            FakeEnomServer.Token,
            FakeEnomServer.Uid,
            "Lovelace",
            "ada@example.test");
        RegistrarContract.AssertHidesSecrets(harness.Connection, FakeEnomServer.Token, FakeEnomServer.Uid);
    }
}
