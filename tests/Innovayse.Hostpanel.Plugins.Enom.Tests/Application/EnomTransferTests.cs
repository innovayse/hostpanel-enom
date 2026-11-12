using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Application;

/// <summary>Transfers in and out: what is refused, what is found, and how a transfer in is followed.</summary>
public sealed class EnomTransferTests
{
    /// <summary>Builds the context of a transfer in.</summary>
    /// <param name="harness">The harness.</param>
    /// <param name="code">The authorization code.</param>
    /// <param name="whoisPrivacy">Whether the transfer asks for privacy.</param>
    /// <returns>The context.</returns>
    private static RegistrarTransferContext Transfer(
        EnomHarness harness,
        string code = "valid-code",
        bool whoisPrivacy = false)
    {
        return new RegistrarTransferContext(harness.Connection, "moved.com", code, whoisPrivacy, EnomHarness.Contact);
    }

    /// <summary>
    /// A transfer starts as an order that still needs polling, and sends the code, the lock and the contact.
    /// </summary>
    [Fact]
    public async Task Transfer_StartsAnOrderThatNeedsPolling()
    {
        var harness = new EnomHarness();

        var result = await harness.Plugin.TransferAsync(Transfer(harness), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var order = result.Value;
        Assert.NotNull(order);
        Assert.True(order.RequiresPolling);
        var request = Assert.Single(harness.Server.Requests, candidate => candidate.Command == "TP_CreateOrder");
        Assert.Equal("valid-code", request.Query["AuthInfo1"]);
        Assert.Equal("1", request.Query["Lock"]);
        Assert.Equal("moved", request.Query["SLD1"]);
        Assert.Equal("com", request.Query["TLD1"]);
    }

    /// <summary>The authorization code of the host never appears in a log line.</summary>
    [Fact]
    public async Task Transfer_NeverLogsTheCode()
    {
        var harness = new EnomHarness();

        await harness.Plugin.TransferAsync(Transfer(harness, "wrong-code"), CancellationToken.None);

        Assert.All(
            harness.Logger.Messages,
            line => Assert.DoesNotContain("wrong-code", line, StringComparison.Ordinal));
    }

    /// <summary>
    /// A code the current registrar rejects is the refusal of an invalid code; an empty code is refused without an
    /// order.
    /// </summary>
    [Fact]
    public async Task Transfer_BadCode_IsRefusedAsAnInvalidCode()
    {
        var harness = new EnomHarness();

        var rejected = await harness.Plugin.TransferAsync(Transfer(harness, "wrong-code"), CancellationToken.None);
        var empty = await harness.Plugin.TransferAsync(Transfer(harness, " "), CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.EppCodeInvalid, rejected.Reason);
        Assert.Equal(RegistrarRefusalReason.EppCodeInvalid, empty.Reason);
        Assert.Empty(harness.Server.TransferOrders);
    }

    /// <summary>
    /// A transfer that asks for privacy is refused without an order, because Enom sells privacy for a transfer at a
    /// price the plugin cannot read.
    /// </summary>
    [Fact]
    public async Task Transfer_WithPrivacy_IsRefusedWithoutAnOrder()
    {
        var harness = new EnomHarness();

        var result = await harness.Plugin.TransferAsync(Transfer(harness, whoisPrivacy: true), CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.Other, result.Reason);
        Assert.Empty(harness.Server.TransferOrders);
    }

    /// <summary>
    /// A contact Enom cannot take, and a contact with an organization, are refused as an invalid contact without an
    /// order.
    /// </summary>
    [Fact]
    public async Task Transfer_InvalidContact_IsRefusedWithoutAnOrder()
    {
        var harness = new EnomHarness();
        var national = EnomHarness.Contact with { Phone = "0123456789" };
        var company = EnomHarness.Contact with { Organization = "Example Ltd" };

        var first = await harness.Plugin.TransferAsync(
            Transfer(harness) with { Contact = national },
            CancellationToken.None);
        var second = await harness.Plugin.TransferAsync(
            Transfer(harness) with { Contact = company },
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.ContactInvalid, first.Reason);
        Assert.Equal(RegistrarRefusalReason.ContactInvalid, second.Reason);
        Assert.Empty(harness.Server.TransferOrders);
    }

    /// <summary>
    /// A repeat after a lost answer is already applied even when the host now sends an empty code, another contact or
    /// asks for privacy, because the account is read before the input is judged.
    /// </summary>
    [Fact]
    public async Task Transfer_RepeatWithChangedInput_IsAlreadyApplied()
    {
        var harness = new EnomHarness();
        await harness.Plugin.TransferAsync(Transfer(harness), CancellationToken.None);
        var changedContact = EnomHarness.Contact with { Phone = "0123456789" };

        var emptyCode = await harness.Plugin.TransferAsync(Transfer(harness, " "), CancellationToken.None);
        var otherContact = await harness.Plugin.TransferAsync(
            Transfer(harness) with { Contact = changedContact },
            CancellationToken.None);
        var withPrivacy = await harness.Plugin.TransferAsync(
            Transfer(harness, whoisPrivacy: true),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, emptyCode.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, otherContact.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, withPrivacy.Outcome);
        Assert.Single(harness.Server.TransferOrders);
    }

    /// <summary>A domain the account already holds is already applied whatever the host now sends.</summary>
    [Fact]
    public async Task Transfer_HeldDomainWithChangedInput_IsAlreadyApplied()
    {
        var harness = new EnomHarness();
        harness.Server.Hold("moved.com");

        var result = await harness.Plugin.TransferAsync(Transfer(harness, string.Empty), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        Assert.Empty(harness.Server.TransferOrders);
    }

    /// <summary>A domain the account already holds is a transfer that is complete.</summary>
    [Fact]
    public async Task Transfer_DomainAlreadyHeld_IsAlreadyAppliedAndComplete()
    {
        var harness = new EnomHarness();
        harness.Server.Hold("moved.com");

        var result = await harness.Plugin.TransferAsync(Transfer(harness), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.AlreadyApplied, result.Outcome);
        var order = result.Value;
        Assert.NotNull(order);
        Assert.False(order.RequiresPolling);
        Assert.Equal(0, harness.Server.Count("TP_CreateOrder"));
    }

    /// <summary>A cancelled earlier order does not stand in the way of a new transfer.</summary>
    [Fact]
    public async Task Transfer_AfterACancelledOrder_StartsANewOne()
    {
        var harness = new EnomHarness();
        harness.Server.TransferOrders.Add(
            new FakeEnomTransferOrder { Id = 1, Domain = "moved.com", Status = EnomTransferStatus.Canceled });

        var result = await harness.Plugin.TransferAsync(Transfer(harness), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        Assert.Equal(2, harness.Server.TransferOrders.Count);
    }

    /// <summary>A transfer that is still running keeps polling, and one that finished is active.</summary>
    [Fact]
    public async Task CheckDomainActive_FollowsTheTransfer()
    {
        var harness = new EnomHarness();
        var order = new FakeEnomTransferOrder { Id = 1, Domain = "moved.com", Status = EnomTransferStatus.Processing };
        harness.Server.TransferOrders.Add(order);

        var running = await harness.Plugin.CheckDomainActiveAsync(harness.On("moved.com"), CancellationToken.None);
        harness.Server.Hold("moved.com");
        var finished = await harness.Plugin.CheckDomainActiveAsync(harness.On("moved.com"), CancellationToken.None);

        Assert.True(Assert.IsType<RegistrarOrder>(running.Value).RequiresPolling);
        Assert.False(Assert.IsType<RegistrarOrder>(finished.Value).RequiresPolling);
        Assert.NotNull(Assert.IsType<RegistrarOrder>(finished.Value).ExpiresAt);
    }

    /// <summary>A transfer that failed is a refusal with the reason, not an endless poll.</summary>
    /// <param name="status">
    /// The status of the order, as the number of its enum value: the enum is internal and a test method cannot expose
    /// it.
    /// </param>
    /// <param name="reason">The refusal.</param>
    [Theory]
    [InlineData((int)EnomTransferStatus.AuthorizationFailed, RegistrarRefusalReason.EppCodeInvalid)]
    [InlineData((int)EnomTransferStatus.Canceled, RegistrarRefusalReason.TransferNotAllowed)]
    public async Task CheckDomainActive_FailedTransfer_IsRefused(int status, RegistrarRefusalReason reason)
    {
        var harness = new EnomHarness();
        harness.Server.TransferOrders.Add(
            new FakeEnomTransferOrder { Id = 1, Domain = "moved.com", Status = (EnomTransferStatus)status });

        var result = await harness.Plugin.CheckDomainActiveAsync(harness.On("moved.com"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Equal(reason, result.Reason);
    }

    /// <summary>Every status of an order that is still running keeps the poll going.</summary>
    /// <param name="status">
    /// The status of the order, as the number of its enum value: the enum is internal and a test method cannot expose
    /// it.
    /// </param>
    [Theory]
    [InlineData((int)EnomTransferStatus.New)]
    [InlineData((int)EnomTransferStatus.AuthorizationSucceeded)]
    [InlineData((int)EnomTransferStatus.Processing)]
    [InlineData((int)EnomTransferStatus.Queued)]
    [InlineData((int)EnomTransferStatus.ReadyForBilling)]
    public async Task CheckDomainActive_RunningOrder_KeepsPolling(int status)
    {
        var harness = new EnomHarness();
        harness.Server.TransferOrders.Add(
            new FakeEnomTransferOrder { Id = 1, Domain = "moved.com", Status = (EnomTransferStatus)status });

        var result = await harness.Plugin.CheckDomainActiveAsync(harness.On("moved.com"), CancellationToken.None);

        Assert.True(Assert.IsType<RegistrarOrder>(result.Value).RequiresPolling);
    }

    /// <summary>
    /// An order that says complete while the account does not hold the domain contradicts itself, so the plugin throws
    /// as for an unknown state instead of reporting either outcome.
    /// </summary>
    [Fact]
    public async Task CheckDomainActive_CompleteOrderButDomainNotHeld_Throws()
    {
        var harness = new EnomHarness();
        harness.Server.TransferOrders.Add(
            new FakeEnomTransferOrder { Id = 1, Domain = "moved.com", Status = EnomTransferStatus.Complete });

        var exception = await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.CheckDomainActiveAsync(harness.On("moved.com"), CancellationToken.None));

        Assert.Equal(EnomApiFault.UnknownValue, exception.Fault);
    }

    /// <summary>
    /// A status of an order the plugin does not know makes it throw instead of guess, with the same fault as a complete
    /// order for a domain that is not held, because both end in the one default arm of the status switch.
    /// </summary>
    [Fact]
    public async Task CheckDomainActive_UnknownOrderStatus_Throws()
    {
        var harness = new EnomHarness();
        harness.Server.TransferOrders.Add(
            new FakeEnomTransferOrder { Id = 1, Domain = "moved.com", Status = (EnomTransferStatus)42 });

        var exception = await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.CheckDomainActiveAsync(harness.On("moved.com"), CancellationToken.None));

        Assert.Equal(EnomApiFault.UnknownValue, exception.Fault);
    }

    /// <summary>A transfer that is already complete cannot be cancelled.</summary>
    [Fact]
    public async Task CancelTransfer_CompleteTransfer_IsRefused()
    {
        var harness = new EnomHarness();
        harness.Server.TransferOrders.Add(
            new FakeEnomTransferOrder { Id = 1, Domain = "moved.com", Status = EnomTransferStatus.Complete });

        var result = await harness.Plugin.CancelTransferAsync(harness.On("moved.com"), CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.TransferNotAllowed, result.Reason);
        Assert.Equal(0, harness.Server.Count("TP_CancelOrder"));
    }

    /// <summary>
    /// The outgoing preparation unlocks the domain and has the code mailed on every call; the code itself is never
    /// read.
    /// </summary>
    [Fact]
    public async Task InitiateOutgoingTransfer_UnlocksAndMailsTheCode()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("kept.com");

        var first = await harness.Plugin.InitiateOutgoingTransferAsync(harness.On("kept.com"), CancellationToken.None);
        var second = await harness.Plugin.InitiateOutgoingTransferAsync(harness.On("kept.com"), CancellationToken.None);
        var code = await harness.Plugin.GetEppCodeAsync(harness.On("kept.com"), CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, first.Outcome);
        Assert.Equal(PanelOperationOutcome.AlreadyApplied, second.Outcome);
        Assert.False(held.Locked);
        Assert.Equal(2, held.AuthorizationMails);
        Assert.Equal(PanelOperationOutcome.NotSupported, code.Outcome);
    }
}
