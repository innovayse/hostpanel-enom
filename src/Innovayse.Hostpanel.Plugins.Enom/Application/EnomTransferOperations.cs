using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Enom.Application.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// Transferring domains in and out. A transfer in is an order at Enom that runs for days, so the operations find the
/// order an earlier attempt created, and the domain itself once the transfer is complete, before they create anything.
/// </summary>
internal sealed class EnomTransferOperations
{
    /// <summary>The calls to Enom about a domain: whether the account holds it and its lock.</summary>
    private readonly IEnomDomainApi _domains;

    /// <summary>The calls to Enom about transfers.</summary>
    private readonly IEnomTransferApi _transfers;

    /// <summary>Initializes the operations.</summary>
    /// <param name="domains">The calls to Enom about a domain.</param>
    /// <param name="transfers">The calls to Enom about transfers.</param>
    public EnomTransferOperations(IEnomDomainApi domains, IEnomTransferApi transfers)
    {
        _domains = domains;
        _transfers = transfers;
    }

    /// <summary>Starts a transfer in, or finds the one an earlier attempt started.</summary>
    /// <param name="context">The account, the name, the authorization code and the contact.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order, already applied for a transfer under way or complete, or a refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> TransferAsync(
        RegistrarTransferContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryAccount(context.Connection, out var account))
        {
            return EnomResults.Fault<RegistrarOrder>(EnomTargetFault.NotConfigured);
        }

        if (!EnomDomainName.TryParse(context.DomainName, out var name))
        {
            return Refused(RegistrarRefusalReason.DomainUnavailable);
        }

        // What the account holds is read before the input is judged: a repeat of a transfer that went through must
        // answer already applied even when the host now sends an empty code or another contact.
        var earlier = await FindEarlierTransferAsync(account, name, ct);
        if (earlier is not null)
        {
            return earlier;
        }

        if (string.IsNullOrWhiteSpace(context.EppCode))
        {
            return Refused(RegistrarRefusalReason.EppCodeInvalid);
        }

        // Enom sells its privacy service for a transfer only at a price the plugin cannot read, so the request is
        // refused instead of being carried out without what it asked for.
        if (context.WhoisPrivacy)
        {
            return Refused(RegistrarRefusalReason.Other);
        }

        if (!EnomContactMapper.TryToEnom(context.Contact, out var registrant)
            || !EnomContactMapper.TryToEnom(context.RoleContacts, registrant, out var roles))
        {
            return Refused(RegistrarRefusalReason.ContactInvalid);
        }

        var (attributes, attributesRefusal) = await EnomExtendedAttributeChecks.ResolveAsync(
            _domains,
            account,
            name,
            context.ExtendedAttributes,
            ct);
        if (attributesRefusal is not null)
        {
            return attributesRefusal;
        }

        // The transfer order has no field for the years or for the end user's consent, so the years and the agreement
        // of the host are not sent: Enom renews a transferred domain by its own rule.
        var created = await _transfers.CreateAsync(
            account,
            new EnomTransferPurchase(name, context.EppCode.Trim(), registrant, roles, attributes),
            ct);
        return created.Succeeded(out var createFailure)
            ? ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(new RegistrarOrder(name.Full, null, true))
            : EnomResults.Failure<RegistrarOrder>(createFailure, RegistrarRefusalReason.TransferNotAllowed);
    }

    /// <summary>Asks whether a registration or transfer that was not finished is now active.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The order, still polling while a transfer runs, not found, or a refusal for a transfer that failed.
    /// </returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> CheckDomainActiveAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(context.Connection, context.Domain, out var target, out var fault))
        {
            return EnomResults.Fault<RegistrarOrder>(fault);
        }

        var held = await _domains.GetInfoAsync(target.Account, target.Name, ct);
        if (held.Succeeded(out var info, out var heldFailure))
        {
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(
                new RegistrarOrder(target.Name.Full, info.ExpiresAt, false));
        }

        if (heldFailure != EnomFailureKind.DomainNotHeld)
        {
            return EnomResults.Failure<RegistrarOrder>(heldFailure);
        }

        var listed = await _transfers.GetOrdersAsync(target.Account, target.Name, ct);
        if (!listed.Succeeded(out var orders, out var listFailure))
        {
            return EnomResults.Failure<RegistrarOrder>(listFailure);
        }

        var latest = Latest(orders);
        if (latest is null)
        {
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.NotFound();
        }

        return latest.Status switch
        {
            EnomTransferStatus.AuthorizationFailed => Refused(RegistrarRefusalReason.EppCodeInvalid),
            EnomTransferStatus.Canceled => Refused(RegistrarRefusalReason.TransferNotAllowed),
            EnomTransferStatus.New
                or EnomTransferStatus.AuthorizationSucceeded
                or EnomTransferStatus.Processing
                or EnomTransferStatus.Queued
                or EnomTransferStatus.ReadyForBilling => ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(
                    new RegistrarOrder(target.Name.Full, null, true)),

            // A complete order contradicts a domain the account does not hold: the plugin cannot tell whether the
            // transfer ended or the account lost the domain again. A status the plugin does not know is as unclear.
            // Neither is reported as an outcome, so both throw.
            _ => throw UnknownOrderState(),
        };
    }

    /// <summary>Cancels an incoming transfer that has not completed.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Done, already applied for a transfer that is already off, not found, or a refusal for one that cannot be
    /// cancelled.
    /// </returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<OperationResult<RegistrarRefusalReason>> CancelTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(context.Connection, context.Domain, out var target, out var fault))
        {
            return EnomResults.Fault(fault);
        }

        var listed = await _transfers.GetOrdersAsync(target.Account, target.Name, ct);
        if (!listed.Succeeded(out var orders, out var listFailure))
        {
            return EnomResults.Failure(listFailure, RegistrarRefusalReason.TransferNotAllowed);
        }

        var latest = Latest(orders);
        if (latest is null)
        {
            return OperationResult<RegistrarRefusalReason>.NotFound();
        }

        if (latest.Status is EnomTransferStatus.Canceled or EnomTransferStatus.AuthorizationFailed)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        if (!IsInProgress(latest.Status))
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.TransferNotAllowed);
        }

        var cancelled = await _transfers.CancelAsync(target.Account, latest.Id, ct);
        return cancelled.Succeeded(out var failure)
            ? OperationResult<RegistrarRefusalReason>.Done()
            : EnomResults.Failure(failure, RegistrarRefusalReason.TransferNotAllowed);
    }

    /// <summary>
    /// Prepares an outgoing transfer: unlocks the domain and has Enom mail a fresh authorization code to the
    /// registrant, which is the only way Enom hands the code over. Enom offers no way to read whether a code was mailed
    /// already or which one is valid, so the mail is sent on every call: a call that unlocked the domain and then lost
    /// its answer must still end with the code on its way. A repeat therefore replaces the code of the earlier mail,
    /// and only the latest mail holds a valid code.
    /// </summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Done when the domain was unlocked now, already applied when it was unlocked already, not found, or a refusal.
    /// </returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<OperationResult<RegistrarRefusalReason>> InitiateOutgoingTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(context.Connection, context.Domain, out var target, out var fault))
        {
            return EnomResults.Fault(fault);
        }

        var lockState = await _domains.GetRegistrarLockAsync(target.Account, target.Name, ct);
        if (!lockState.Succeeded(out var locked, out var lockFailure))
        {
            return EnomResults.Failure(lockFailure, RegistrarRefusalReason.TransferNotAllowed);
        }

        if (locked.Enabled)
        {
            var unlocked = await _domains.SetRegistrarLockAsync(target.Account, target.Name, false, ct);
            if (!unlocked.Succeeded(out var unlockFailure))
            {
                return EnomResults.Failure(unlockFailure, RegistrarRefusalReason.TransferNotAllowed);
            }
        }

        var sent = await _transfers.SendAuthorizationAsync(target.Account, target.Name, ct);
        if (!sent.Succeeded(out var sendFailure))
        {
            return EnomResults.Failure(sendFailure, RegistrarRefusalReason.TransferNotAllowed);
        }

        return locked.Enabled
            ? OperationResult<RegistrarRefusalReason>.Done()
            : OperationResult<RegistrarRefusalReason>.AlreadyDone();
    }

    /// <summary>Finds what an earlier attempt to transfer a domain in left in the account.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The already applied order for a domain the account holds (finished) or a transfer under way or complete (still
    /// polling), a refusal when Enom refused to tell, or <see langword="null"/> when there is no trace of a transfer.
    /// </returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    private async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>?> FindEarlierTransferAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct)
    {
        var held = await _domains.GetInfoAsync(account, name, ct);
        if (held.Succeeded(out var info, out var heldFailure))
        {
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(
                new RegistrarOrder(name.Full, info.ExpiresAt, false));
        }

        if (heldFailure != EnomFailureKind.DomainNotHeld)
        {
            return EnomResults.Failure<RegistrarOrder>(heldFailure, RegistrarRefusalReason.TransferNotAllowed);
        }

        var listed = await _transfers.GetOrdersAsync(account, name, ct);
        if (!listed.Succeeded(out var orders, out var listFailure))
        {
            return listFailure == EnomFailureKind.DomainNotHeld
                ? null
                : EnomResults.Failure<RegistrarOrder>(listFailure, RegistrarRefusalReason.TransferNotAllowed);
        }

        return orders.Any(order => IsInProgress(order.Status) || order.Status == EnomTransferStatus.Complete)
            ? ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(new RegistrarOrder(name.Full, null, true))
            : null;
    }

    /// <summary>Builds the refusal of an order or a poll.</summary>
    /// <param name="reason">The reason.</param>
    /// <returns>The refusal.</returns>
    private static ValueResult<RegistrarOrder, RegistrarRefusalReason> Refused(RegistrarRefusalReason reason)
    {
        return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Refused(reason);
    }

    /// <summary>Finds the latest order: the one with the largest number.</summary>
    /// <param name="orders">The orders of a domain.</param>
    /// <returns>The latest order, or <see langword="null"/> when there is none.</returns>
    private static EnomTransferOrder? Latest(IReadOnlyList<EnomTransferOrder> orders)
    {
        return orders.OrderByDescending(order => order.Id).FirstOrDefault();
    }

    /// <summary>Builds the exception for an order whose state does not fit what the account holds.</summary>
    /// <returns>The exception.</returns>
    private static EnomApiException UnknownOrderState()
    {
        return new EnomApiException(EnomApiFault.UnknownValue, EnomCommand.TpGetOrdersByDomain);
    }

    /// <summary>Tells whether an order is still running: created and not yet complete, failed or cancelled.</summary>
    /// <param name="status">The status of the order.</param>
    /// <returns><see langword="true"/> for an order that is in progress.</returns>
    private static bool IsInProgress(EnomTransferStatus status)
    {
        return status is EnomTransferStatus.New
            or EnomTransferStatus.AuthorizationSucceeded
            or EnomTransferStatus.Processing
            or EnomTransferStatus.Queued
            or EnomTransferStatus.ReadyForBilling;
    }
}
