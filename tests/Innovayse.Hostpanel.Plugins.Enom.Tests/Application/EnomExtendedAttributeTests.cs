using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Application;

/// <summary>
/// The extended attributes and the role contacts of a registration, a transfer in and a contact change: what is sent,
/// what is refused before anything is bought, and what is never put in a log line.
/// </summary>
public sealed class EnomExtendedAttributeTests
{
    /// <summary>The value of an attribute, which is personal data and so must never reach a log line.</summary>
    private const string SecretValue = "personal-registry-value-4711";

    /// <summary>Teaches the fake Enom the attributes of the top level domain us.</summary>
    /// <param name="harness">The harness.</param>
    private static void ListUsAttributes(EnomHarness harness)
    {
        harness.Server.ExtendedAttributes["us"] =
        [
            new("us_nexus", 1, ["C11", "C12"]),
            new("us_purpose", 1, []),
        ];
    }

    /// <summary>Builds the attributes a host sends for the top level domain us.</summary>
    /// <param name="purpose">The value of the free text attribute.</param>
    /// <returns>The attributes by name.</returns>
    private static Dictionary<string, string> UsAttributes(string purpose = "P1")
    {
        return new Dictionary<string, string> { ["us_nexus"] = "C11", ["us_purpose"] = purpose };
    }

    /// <summary>Builds the context of a transfer in of a name.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="name">The domain name.</param>
    /// <returns>The context.</returns>
    private static RegistrarTransferContext Transfer(EnomHarness harness, string name)
    {
        return new RegistrarTransferContext(harness.Connection, name, "valid-code", false, EnomHarness.Contact);
    }

    /// <summary>A registration sends every attribute the host gave as a parameter named by the attribute.</summary>
    [Fact]
    public async Task Register_WithAttributes_SendsThemAsParameters()
    {
        var harness = new EnomHarness();
        ListUsAttributes(harness);

        var result = await harness.Plugin.RegisterAsync(
            harness.Register("fresh.us") with { ExtendedAttributes = UsAttributes() },
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var request = Assert.Single(harness.Server.Requests, candidate => candidate.Command == "Purchase");
        Assert.Equal("C11", request.Query["us_nexus"]);
        Assert.Equal("P1", request.Query["us_purpose"]);
    }

    /// <summary>A registration that leaves out a required attribute is refused and nothing is bought.</summary>
    [Fact]
    public async Task Register_MissingRequiredAttribute_IsRefusedWithoutAPurchase()
    {
        var harness = new EnomHarness();
        ListUsAttributes(harness);
        var partial = new Dictionary<string, string> { ["us_nexus"] = "C11" };

        var result = await harness.Plugin.RegisterAsync(
            harness.Register("fresh.us") with { ExtendedAttributes = partial },
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(RegistrarRefusalReason.ContactInvalid, result.Reason);
        Assert.Equal(0, harness.Server.Count("purchase"));
    }

    /// <summary>
    /// An attribute Enom does not list, or a value outside its options, is refused and nothing is bought.
    /// </summary>
    [Fact]
    public async Task Register_UnknownAttributeOrBadOption_IsRefusedWithoutAPurchase()
    {
        var harness = new EnomHarness();
        ListUsAttributes(harness);
        var unknown = UsAttributes();
        unknown["us_other"] = "x";
        var badOption = UsAttributes();
        badOption["us_nexus"] = "C99";

        var withUnknown = await harness.Plugin.RegisterAsync(
            harness.Register("fresh.us") with { ExtendedAttributes = unknown },
            CancellationToken.None);
        var withBadOption = await harness.Plugin.RegisterAsync(
            harness.Register("fresh.us") with { ExtendedAttributes = badOption },
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.ContactInvalid, withUnknown.Reason);
        Assert.Equal(RegistrarRefusalReason.ContactInvalid, withBadOption.Reason);
        Assert.Equal(0, harness.Server.Count("purchase"));
    }

    /// <summary>
    /// A registration that gives no attribute never asks Enom for them and behaves as it always did, whatever the top
    /// level domain lists.
    /// </summary>
    [Fact]
    public async Task Register_WithoutAttributes_DoesNotReadTheAttributes()
    {
        var harness = new EnomHarness();
        ListUsAttributes(harness);

        var result = await harness.Plugin.RegisterAsync(harness.Register("fresh.us"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(0, harness.Server.Count("getextattributes"));
        var request = Assert.Single(harness.Server.Requests, candidate => candidate.Command == "Purchase");
        Assert.False(request.Query.ContainsKey("us_nexus"));
    }

    /// <summary>A registration sends the name Enom lists for an attribute, not the name the host wrote.</summary>
    [Fact]
    public async Task Register_AttributeNamedInAnotherCase_SendsEnomsName()
    {
        var harness = new EnomHarness();
        ListUsAttributes(harness);
        var attributes = new Dictionary<string, string> { ["US_NEXUS"] = "C11", ["Us_Purpose"] = "P1" };

        var result = await harness.Plugin.RegisterAsync(
            harness.Register("fresh.us") with { ExtendedAttributes = attributes },
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var request = Assert.Single(harness.Server.Requests, candidate => candidate.Command == "Purchase");
        Assert.Contains(request.Query.Keys, key => key == "us_nexus");
        Assert.Contains(request.Query.Keys, key => key == "us_purpose");
        Assert.DoesNotContain(request.Query.Keys, key => key is "US_NEXUS" or "Us_Purpose");
    }

    /// <summary>Two host names that match the same attribute are refused and nothing is bought.</summary>
    [Fact]
    public async Task Register_TwoNamesForOneAttribute_IsRefusedWithoutAPurchase()
    {
        var harness = new EnomHarness();
        ListUsAttributes(harness);
        var attributes = UsAttributes();
        attributes["US_NEXUS"] = "C12";

        var result = await harness.Plugin.RegisterAsync(
            harness.Register("fresh.us") with { ExtendedAttributes = attributes },
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.ContactInvalid, result.Reason);
        Assert.Equal(0, harness.Server.Count("purchase"));
    }

    /// <summary>A repeat of a registration the account already holds never asks Enom for the attributes.</summary>
    [Fact]
    public async Task Register_HeldDomain_DoesNotReadTheAttributes()
    {
        var harness = new EnomHarness();
        harness.Server.Hold("kept.us");

        var result = await harness.Plugin.RegisterAsync(
            harness.Register("kept.us") with { ExtendedAttributes = UsAttributes() },
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Equal(0, harness.Server.Count("getextattributes"));
    }

    /// <summary>The value of an attribute never appears in a log line, even when Enom refuses the order.</summary>
    [Fact]
    public async Task Register_NeverLogsAnAttributeValue()
    {
        var harness = new EnomHarness { Server = { OutOfFunds = true } };
        ListUsAttributes(harness);

        await harness.Plugin.RegisterAsync(
            harness.Register("fresh.us") with { ExtendedAttributes = UsAttributes(SecretValue) },
            CancellationToken.None);

        Assert.All(
            harness.Logger.Messages,
            line => Assert.DoesNotContain(SecretValue, line, StringComparison.Ordinal));
    }

    /// <summary>
    /// A registration sends the contacts the host gave for the roles, and the registrant for the others.
    /// </summary>
    [Fact]
    public async Task Register_WithRoleContacts_SendsTheRegistrantForTheRolesLeftEmpty()
    {
        var harness = new EnomHarness();
        var roles = new RegistrarRoleContacts(
            EnomHarness.Contact with { FirstName = "Grace" },
            null,
            EnomHarness.Contact with { FirstName = "Alan" });

        var result = await harness.Plugin.RegisterAsync(
            harness.Register("fresh.com") with { RoleContacts = roles },
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var request = Assert.Single(harness.Server.Requests, candidate => candidate.Command == "Purchase");
        Assert.Equal("Ada", request.Query["RegistrantFirstName"]);
        Assert.Equal("Grace", request.Query["AdminFirstName"]);
        Assert.Equal("Alan", request.Query["AuxBillingFirstName"]);
        Assert.Equal("Ada", request.Query["TechFirstName"]);
    }

    /// <summary>
    /// A registration without role contacts sends the registrant in every role, never leaving one to Enom.
    /// </summary>
    [Fact]
    public async Task Register_WithoutRoleContacts_SendsTheRegistrantInEveryRole()
    {
        var harness = new EnomHarness();

        var result = await harness.Plugin.RegisterAsync(harness.Register("fresh.com"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var request = Assert.Single(harness.Server.Requests, candidate => candidate.Command == "Purchase");
        Assert.Equal("Ada", request.Query["TechFirstName"]);
        Assert.Equal("Ada", request.Query["AdminFirstName"]);
        Assert.Equal("Ada", request.Query["AuxBillingFirstName"]);
        Assert.Equal(request.Query["RegistrantEmailAddress"], request.Query["AdminEmailAddress"]);
    }

    /// <summary>A role contact Enom cannot take is refused as an invalid contact before anything is bought.</summary>
    [Fact]
    public async Task Register_InvalidRoleContact_IsRefusedWithoutAPurchase()
    {
        var harness = new EnomHarness();
        var roles = new RegistrarRoleContacts(null, EnomHarness.Contact with { Phone = "0123456789" }, null);

        var result = await harness.Plugin.RegisterAsync(
            harness.Register("fresh.com") with { RoleContacts = roles },
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.ContactInvalid, result.Reason);
        Assert.Equal(0, harness.Server.Count("check"));
        Assert.Equal(0, harness.Server.Count("purchase"));
    }

    /// <summary>A transfer in sends the attributes and the role contacts of the host.</summary>
    [Fact]
    public async Task Transfer_WithAttributesAndRoles_SendsThem()
    {
        var harness = new EnomHarness();
        ListUsAttributes(harness);
        var context = Transfer(harness, "moved.us") with
        {
            ExtendedAttributes = UsAttributes(),
            RoleContacts = new RegistrarRoleContacts(null, null, EnomHarness.Contact with { FirstName = "Alan" }),
        };

        var result = await harness.Plugin.TransferAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var request = Assert.Single(harness.Server.Requests, candidate => candidate.Command == "TP_CreateOrder");
        Assert.Equal("C11", request.Query["us_nexus"]);
        Assert.Equal("Alan", request.Query["AuxBillingFirstName"]);
        Assert.Equal("Ada", request.Query["AdminFirstName"]);
    }

    /// <summary>A transfer in that leaves out a required attribute is refused and no order is created.</summary>
    [Fact]
    public async Task Transfer_MissingRequiredAttribute_IsRefusedWithoutAnOrder()
    {
        var harness = new EnomHarness();
        ListUsAttributes(harness);
        var context = Transfer(harness, "moved.us") with
        {
            ExtendedAttributes = new Dictionary<string, string> { ["us_nexus"] = "C11" },
        };

        var result = await harness.Plugin.TransferAsync(context, CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.ContactInvalid, result.Reason);
        Assert.Empty(harness.Server.TransferOrders);
    }

    /// <summary>A transfer in that gives no attribute never asks Enom for them and behaves as it always did.</summary>
    [Fact]
    public async Task Transfer_WithoutAttributes_DoesNotReadTheAttributes()
    {
        var harness = new EnomHarness();
        ListUsAttributes(harness);

        var result = await harness.Plugin.TransferAsync(Transfer(harness, "moved.us"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(0, harness.Server.Count("getextattributes"));
        Assert.Single(harness.Server.TransferOrders);
    }

    /// <summary>A transfer in sends the name Enom lists for an attribute, not the name the host wrote.</summary>
    [Fact]
    public async Task Transfer_AttributeNamedInAnotherCase_SendsEnomsName()
    {
        var harness = new EnomHarness();
        ListUsAttributes(harness);
        var context = Transfer(harness, "moved.us") with
        {
            ExtendedAttributes = new Dictionary<string, string> { ["US_NEXUS"] = "C11", ["US_PURPOSE"] = "P1" },
        };

        var result = await harness.Plugin.TransferAsync(context, CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var request = Assert.Single(harness.Server.Requests, candidate => candidate.Command == "TP_CreateOrder");
        Assert.Contains(request.Query.Keys, key => key == "us_nexus");
        Assert.DoesNotContain(request.Query.Keys, key => key == "US_NEXUS");
    }

    /// <summary>
    /// The transfer order has no field for the years or the consent of the host, so a transfer with both sends the same
    /// parameters as one without.
    /// </summary>
    [Fact]
    public async Task Transfer_YearsAndAgreement_AreNotSent()
    {
        var plain = new EnomHarness();
        var extra = new EnomHarness();
        var agreement = new RegistrarAgreement("203.0.113.7", DateTimeOffset.UnixEpoch);

        await plain.Plugin.TransferAsync(Transfer(plain, "moved.com"), CancellationToken.None);
        await extra.Plugin.TransferAsync(
            Transfer(extra, "moved.com") with { Years = 2, Agreement = agreement },
            CancellationToken.None);

        var expected = Assert.Single(plain.Server.Requests, candidate => candidate.Command == "TP_CreateOrder");
        var actual = Assert.Single(extra.Server.Requests, candidate => candidate.Command == "TP_CreateOrder");
        Assert.Equal(
            expected.Query.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase),
            actual.Query.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase));
    }

    /// <summary>
    /// A contact change that carries role contacts or attributes is refused, because it cannot be applied whole.
    /// </summary>
    [Fact]
    public async Task SetContact_WithRolesOrAttributes_IsRefusedWithoutAWrite()
    {
        var harness = new EnomHarness();
        harness.Server.Hold("kept.us");
        var context = new RegistrarContactContext(
            harness.Connection,
            EnomHarness.Domain("kept.us"),
            EnomHarness.Contact);

        var withRoles = await harness.Plugin.SetContactAsync(
            context with { RoleContacts = new RegistrarRoleContacts(EnomHarness.Contact, null, null) },
            CancellationToken.None);
        var withAttributes = await harness.Plugin.SetContactAsync(
            context with { ExtendedAttributes = UsAttributes() },
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.ContactInvalid, withRoles.Reason);
        Assert.Equal(RegistrarRefusalReason.ContactInvalid, withAttributes.Reason);
        Assert.Equal(0, harness.Server.Count("contacts"));
    }
}
