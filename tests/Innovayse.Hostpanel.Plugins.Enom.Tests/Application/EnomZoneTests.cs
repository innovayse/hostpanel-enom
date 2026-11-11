using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Application;

/// <summary>
/// Nameservers, DNS records, e-mail forwarding and the DNS management switch: the rules that go beyond the contract
/// checks.
/// </summary>
public class EnomZoneTests
{
    /// <summary>
    /// A list of nameservers with a name Enom cannot take, or too many, is refused without a request.
    /// </summary>
    [Fact]
    public async Task SetNameservers_InvalidList_IsRefusedWithoutARequest()
    {
        var harness = new EnomHarness();
        harness.Server.Hold("kept.com");
        var domain = EnomHarness.Domain("kept.com");

        var badName = await harness.Plugin.SetNameserversAsync(
            new RegistrarNameserversContext(harness.Connection, domain, ["not a host"]),
            CancellationToken.None);
        var empty = await harness.Plugin.SetNameserversAsync(
            new RegistrarNameserversContext(harness.Connection, domain, []),
            CancellationToken.None);
        var tooMany = await harness.Plugin.SetNameserversAsync(
            new RegistrarNameserversContext(
                harness.Connection,
                domain,
                Enumerable.Range(1, 13).Select(index => $"ns{index}.example.test").ToList()),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.NameserverInvalid, badName.Reason);
        Assert.Equal(RegistrarRefusalReason.NameserverInvalid, empty.Reason);
        Assert.Equal(RegistrarRefusalReason.NameserverInvalid, tooMany.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>
    /// The records Enom keeps in types the host has no name for stay in the zone when another record is added.
    /// </summary>
    [Fact]
    public async Task AddDnsRecord_KeepsRecordsOfTypesTheHostDoesNotShow()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");
        held.Hosts.Add(("URL", "go", "http://target.example.test", null));
        var record = new RegistrarDnsRecord(
            null,
            RegistrarDnsRecordType.Cname,
            "blog",
            "target.example.test",
            300,
            null);

        await harness.Plugin.AddDnsRecordAsync(
            new RegistrarDnsRecordContext(harness.Connection, EnomHarness.Domain("kept.com"), record),
            CancellationToken.None);
        var listed = await harness.Plugin.GetDnsRecordsAsync(harness.On("kept.com"), CancellationToken.None);

        Assert.Contains(held.Hosts, host => host.Type == "URL" && host.Name == "go");
        Assert.Contains(held.Hosts, host => host.Type == "CNAME" && host.Address == "target.example.test.");
        var shown = Assert.IsAssignableFrom<IReadOnlyList<RegistrarDnsRecord>>(listed.Value);
        var only = Assert.Single(shown);
        Assert.Equal("blog", only.Host);
        Assert.Null(only.Id);
    }

    /// <summary>Record types Enom keeps elsewhere are not supported, and a record without a value is refused.</summary>
    [Fact]
    public async Task AddDnsRecord_UnsupportedOrIncomplete_IsAnswered()
    {
        var harness = new EnomHarness();
        harness.Server.Hold("kept.com");
        var domain = EnomHarness.Domain("kept.com");

        var ns = await harness.Plugin.AddDnsRecordAsync(
            new RegistrarDnsRecordContext(
                harness.Connection,
                domain,
                new RegistrarDnsRecord(null, RegistrarDnsRecordType.Ns, "sub", "ns.example.test", 300, null)),
            CancellationToken.None);
        var empty = await harness.Plugin.AddDnsRecordAsync(
            new RegistrarDnsRecordContext(
                harness.Connection,
                domain,
                new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "www", " ", 300, null)),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotSupported, ns.Outcome);
        Assert.Equal(RegistrarRefusalReason.DnsRecordInvalid, empty.Reason);
        Assert.Equal(0, harness.Server.Count("SetHosts"));
    }

    /// <summary>
    /// A zone Enom does not host answers not supported for reads and changes, and a record that is missing is not found
    /// on update.
    /// </summary>
    [Fact]
    public async Task DnsRecords_ZoneNotHostedOrRecordMissing_AreAnswered()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");
        var record = new RegistrarDnsRecord(null, RegistrarDnsRecordType.A, "www", "192.0.2.1", 300, null);
        var domain = EnomHarness.Domain("kept.com");

        var missing = await harness.Plugin.UpdateDnsRecordAsync(
            new RegistrarDnsRecordUpdateContext(
                harness.Connection,
                domain,
                record,
                record with { Value = "192.0.2.2" }),
            CancellationToken.None);
        held.UsesEnomDns = false;
        var read = await harness.Plugin.GetDnsRecordsAsync(harness.On("kept.com"), CancellationToken.None);
        var add = await harness.Plugin.AddDnsRecordAsync(
            new RegistrarDnsRecordContext(harness.Connection, domain, record),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, missing.Outcome);
        Assert.Equal(PanelOperationOutcome.NotSupported, read.Outcome);
        Assert.Equal(PanelOperationOutcome.NotSupported, add.Outcome);
    }

    /// <summary>
    /// A zone with a record of a type the plugin does not know makes the plugin throw rather than write the zone
    /// without it.
    /// </summary>
    [Fact]
    public async Task DnsRecords_UnknownRecordType_Throws()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");
        held.Hosts.Add(("SRV", "_sip", "sip.example.test", null));

        await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.GetDnsRecordsAsync(harness.On("kept.com"),
            CancellationToken.None));
    }

    /// <summary>A mail record is written with its preference and a full name with the closing dot.</summary>
    [Fact]
    public async Task AddDnsRecord_MailRecord_IsWrittenWithItsPreference()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");
        var record = new RegistrarDnsRecord(null, RegistrarDnsRecordType.Mx, "@", "mail.example.test", 300, 20);

        await harness.Plugin.AddDnsRecordAsync(
            new RegistrarDnsRecordContext(harness.Connection, EnomHarness.Domain("kept.com"), record),
            CancellationToken.None);

        Assert.Equal(new[] { ("MX", "@", "mail.example.test.", (int?)20) }, held.Hosts);
    }

    /// <summary>
    /// Switching DNS management off on a zone Enom hosts is not supported, and on a zone it does not host it already is
    /// off.
    /// </summary>
    [Fact]
    public async Task SetDnsManagement_Off_DependsOnWhoHostsTheZone()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");

        var hosted = await harness.Plugin.SetDnsManagementAsync(
            harness.Flag("kept.com", false),
            CancellationToken.None);
        held.UsesEnomDns = false;
        var elsewhere = await harness.Plugin.SetDnsManagementAsync(
            harness.Flag("kept.com", false),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotSupported, hosted.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, elsewhere.Outcome);
    }

    /// <summary>
    /// A rule for a source that already forwards elsewhere is refused, a source at another domain is refused, and
    /// neither writes.
    /// </summary>
    [Fact]
    public async Task AddEmailForwardingRule_Conflicts_AreRefused()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");
        held.Rules.Add(("info", "old@example.test"));
        var domain = EnomHarness.Domain("kept.com");

        var clash = await harness.Plugin.AddEmailForwardingRuleAsync(
            new RegistrarEmailForwardingRuleContext(
                harness.Connection,
                domain,
                new RegistrarEmailForwardingRule("info@kept.com", "new@example.test")),
            CancellationToken.None);
        var elsewhere = await harness.Plugin.AddEmailForwardingRuleAsync(
            new RegistrarEmailForwardingRuleContext(
                harness.Connection,
                domain,
                new RegistrarEmailForwardingRule("info@other.com", "new@example.test")),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.Other, clash.Reason);
        Assert.Equal(RegistrarRefusalReason.Other, elsewhere.Reason);
        Assert.Equal(0, harness.Server.Count("Forwarding"));
    }

    /// <summary>Forwarding needs Enom's nameservers, and an update of a rule that is not there is not found.</summary>
    [Fact]
    public async Task EmailForwarding_NotHostedOrRuleMissing_AreAnswered()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");
        var domain = EnomHarness.Domain("kept.com");
        var rule = new RegistrarEmailForwardingRule("sales@kept.com", "owner@example.test");

        var missing = await harness.Plugin.UpdateEmailForwardingRuleAsync(
            new RegistrarEmailForwardingRuleContext(harness.Connection, domain, rule),
            CancellationToken.None);
        held.UsesEnomDns = false;
        var switched = await harness.Plugin.SetEmailForwardingAsync(
            harness.Flag("kept.com", true),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.NotFound, missing.Outcome);
        Assert.Equal(PanelOperationOutcome.NotSupported, switched.Outcome);
    }
}
