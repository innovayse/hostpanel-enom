using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Enom.Application.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// The operations on a domain as a whole: checking a name, registering, renewing, the registrar lock, the automatic
/// renewal and the connection test. Each one reads what Enom holds first, so that a repeat after a lost answer finds
/// the work of the first attempt and does not do it twice.
/// </summary>
internal sealed class EnomDomainOperations
{
    /// <summary>The calls to Enom about a domain.</summary>
    private readonly IEnomDomainApi _domains;

    /// <summary>The privacy service, which a registration may ask for.</summary>
    private readonly EnomPrivacyOperations _privacy;

    /// <summary>Initializes the operations.</summary>
    /// <param name="domains">The calls to Enom about a domain.</param>
    /// <param name="privacy">The privacy service, which a registration may ask for.</param>
    public EnomDomainOperations(IEnomDomainApi domains, EnomPrivacyOperations privacy)
    {
        _domains = domains;
        _privacy = privacy;
    }

    /// <summary>Checks whether a domain name can be registered now.</summary>
    /// <param name="context">The account and the name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The availability; a name Enom cannot be asked about is not available.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<ValueResult<RegistrarAvailability, RegistrarRefusalReason>> CheckAvailabilityAsync(
        RegistrarAvailabilityContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryAccount(context.Connection, out var account))
        {
            return EnomResults.Fault<RegistrarAvailability>(EnomTargetFault.NotConfigured);
        }

        if (!EnomDomainName.TryParse(context.DomainName, out var name))
        {
            return ValueResult<RegistrarAvailability, RegistrarRefusalReason>.Done(new RegistrarAvailability(false));
        }

        var answer = await _domains.CheckAsync(account, name, ct);
        return answer.Succeeded(out var availability, out var failure)
            ? ValueResult<RegistrarAvailability, RegistrarRefusalReason>.Done(
                new RegistrarAvailability(availability.Status == EnomNameStatus.Available)
                {
                    Reason = ReasonOf(availability.Status),
                })
            : EnomResults.Failure<RegistrarAvailability>(failure);
    }

    /// <summary>
    /// Registers a domain, or finds the registration an earlier attempt made, finished or still under way. A repeat
    /// never buys the privacy service: that is part of the first registration only.
    /// </summary>
    /// <param name="context">The account, the name, the period, the options and the contact.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The order, already applied when the account held the domain or was registering it, or a refusal.
    /// </returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached, answered something the plugin cannot act on, or the privacy service the registration
    /// asked for could not be added to the registered domain.
    /// </exception>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RegisterAsync(
        RegistrarRegisterContext context,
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

        // What the account holds is read before the input is judged: a repeat of a registration that went through must
        // answer already applied even when the host now sends other years or another contact.
        var earlier = await FindEarlierRegistrationAsync(account, name, ct);
        if (earlier is not null)
        {
            return earlier;
        }

        var nameservers = new List<string>();
        foreach (var server in context.Nameservers)
        {
            if (!EnomDomainName.TryParse(server, out var parsed))
            {
                return Refused(RegistrarRefusalReason.NameserverInvalid);
            }

            nameservers.Add(parsed.Full);
        }

        if (nameservers.Count > EnomLimits.MaxNameservers)
        {
            return Refused(RegistrarRefusalReason.NameserverInvalid);
        }

        if (!EnomContactMapper.TryToEnom(context.Contact, out var registrant)
            || !EnomContactMapper.TryToEnom(context.RoleContacts, registrant, out var roles))
        {
            return Refused(RegistrarRefusalReason.ContactInvalid);
        }

        if (context.Years is < EnomLimits.MinYears or > EnomLimits.MaxYears)
        {
            return Refused(RegistrarRefusalReason.Other);
        }

        var check = await _domains.CheckAsync(account, name, ct);
        if (!check.Succeeded(out var availability, out var checkFailure))
        {
            return EnomResults.Failure<RegistrarOrder>(checkFailure);
        }

        if (availability.Status != EnomNameStatus.Available)
        {
            return Refused(RegistrarRefusalReason.DomainUnavailable);
        }

        if (context.Years < availability.MinYears
            || context.Years > availability.MaxYears
            || (context.WhoisPrivacy && !availability.AllowsWhoisPrivacy))
        {
            return Refused(RegistrarRefusalReason.Other);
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

        var purchase = new EnomPurchase(
            name,
            context.Years,
            context.AutoRenew,
            nameservers,
            registrant,
            roles,
            attributes);
        var bought = await _domains.PurchaseAsync(account, purchase, ct);
        if (!bought.Succeeded(out var order, out var purchaseFailure))
        {
            return EnomResults.Failure<RegistrarOrder>(purchaseFailure);
        }

        if (order.Status == EnomOrderStatus.Completed)
        {
            await EnsurePrivacyAsync(new EnomTarget(account, name), context.WhoisPrivacy, ct);
        }

        return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(
            new RegistrarOrder(name.Full, order.ExpiresAt, order.Status == EnomOrderStatus.Pending));
    }

    /// <summary>Renews a domain, unless it is already renewed past the expiry the host holds.</summary>
    /// <param name="context">The account, the domain, the years and the expiry the host holds.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order with the new expiry, already applied for a repeat, not found or a refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RenewAsync(
        RegistrarRenewContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(context.Connection, context.Domain, out var target, out var fault))
        {
            return EnomResults.Fault<RegistrarOrder>(fault);
        }

        if (context.Years is < EnomLimits.MinYears or > EnomLimits.MaxYears)
        {
            return Refused(RegistrarRefusalReason.Other);
        }

        var held = await _domains.GetInfoAsync(target.Account, target.Name, ct);
        if (!held.Succeeded(out var info, out var heldFailure))
        {
            return EnomResults.Failure<RegistrarOrder>(heldFailure);
        }

        if (context.CurrentExpiresAt is { } current
            && info.ExpiresAt >= current.AddYears(context.Years) - EnomLimits.ExpiryTolerance)
        {
            return ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(
                new RegistrarOrder(target.Name.Full, info.ExpiresAt, false));
        }

        var extended = await _domains.ExtendAsync(target.Account, target.Name, context.Years, ct);
        return extended.Succeeded(out var extension, out var failure)
            ? ValueResult<RegistrarOrder, RegistrarRefusalReason>.Done(
                new RegistrarOrder(target.Name.Full, extension.ExpiresAt, false))
            : EnomResults.Failure<RegistrarOrder>(failure);
    }

    /// <summary>Switches the registrar lock of a domain.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, already applied, not found or a refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<OperationResult<RegistrarRefusalReason>> SetRegistrarLockAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(context.Connection, context.Domain, out var target, out var fault))
        {
            return EnomResults.Fault(fault);
        }

        return await EnomSwitches.ApplyAsync(
            () => _domains.GetRegistrarLockAsync(target.Account, target.Name, ct),
            () => _domains.SetRegistrarLockAsync(target.Account, target.Name, context.Enabled, ct),
            context.Enabled);
    }

    /// <summary>Switches the automatic renewal of a domain.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, already applied, not found or a refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<OperationResult<RegistrarRefusalReason>> SetAutoRenewAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(context.Connection, context.Domain, out var target, out var fault))
        {
            return EnomResults.Fault(fault);
        }

        return await EnomSwitches.ApplyAsync(
            () => _domains.GetAutoRenewAsync(target.Account, target.Name, ct),
            () => _domains.SetAutoRenewAsync(target.Account, target.Name, context.Enabled, ct),
            context.Enabled);
    }

    /// <summary>
    /// Checks that the saved credentials work. It answers instead of throwing when Enom cannot be reached.
    /// </summary>
    /// <param name="context">The account to test.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The outcome, with the number of domains when connected.</returns>
    public async Task<PanelConnectionTestResult> TestConnectionAsync(
        RegistrarTestConnectionContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryAccount(context.Connection, out var account))
        {
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.NotConfigured);
        }

        try
        {
            var answer = await _domains.GetBalanceAsync(account, ct);
            if (answer.Succeeded(out var balance, out var failure))
            {
                return PanelConnectionTestResult.Connected(null, balance.DomainCount);
            }

            return PanelConnectionTestResult.Failed(
                failure is EnomFailureKind.NotAuthenticated or EnomFailureKind.AccessDenied
                    ? PanelConnectionOutcome.AuthenticationFailed
                    : PanelConnectionOutcome.Unreachable);
        }
        catch (EnomApiException)
        {
            // The test exists to say whether Enom can be reached, so not getting a usable answer is its answer.
            return PanelConnectionTestResult.Failed(PanelConnectionOutcome.Unreachable);
        }
    }

    /// <summary>Tells why a name cannot be registered, where Enom's check says it.</summary>
    /// <param name="status">What the check found.</param>
    /// <returns>
    /// The reason for a registered name; <see langword="null"/> otherwise, because a premium name and a name in an
    /// early access period are not told apart by the check.
    /// </returns>
    private static RegistrarAvailabilityReason? ReasonOf(EnomNameStatus status)
    {
        return status == EnomNameStatus.Registered ? RegistrarAvailabilityReason.Registered : null;
    }

    /// <summary>
    /// Builds the result of a registration or renewal that was refused for a reason found before Enom was asked.
    /// </summary>
    /// <param name="reason">The reason.</param>
    /// <returns>The refusal.</returns>
    private static ValueResult<RegistrarOrder, RegistrarRefusalReason> Refused(RegistrarRefusalReason reason)
    {
        return ValueResult<RegistrarOrder, RegistrarRefusalReason>.Refused(reason);
    }

    /// <summary>Finds what an earlier registration attempt left in the account.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The already applied order for a domain the account holds (finished) or is registering (still polling), a refusal
    /// when Enom refused to tell, or <see langword="null"/> when the account has no trace of the name.
    /// </returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    private async Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>?> FindEarlierRegistrationAsync(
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
            return EnomResults.Failure<RegistrarOrder>(heldFailure);
        }

        var registration = await _domains.GetRegistrationAsync(account, name, ct);
        if (!registration.Succeeded(out var state, out var registrationFailure))
        {
            return registrationFailure == EnomFailureKind.DomainNotHeld
                ? null
                : EnomResults.Failure<RegistrarOrder>(registrationFailure);
        }

        return state.Status == EnomRegistrationStatus.Processing
            ? ValueResult<RegistrarOrder, RegistrarRefusalReason>.AlreadyDone(new RegistrarOrder(name.Full, null, true))
            : null;
    }

    /// <summary>
    /// Puts the privacy service in the state a registration asked for. The domain is already registered, so a refusal
    /// here cannot be answered as a refused registration: the plugin throws, carrying the refusal, and the host treats
    /// the registration as unfinished. A retry finds the domain and answers already applied without buying anything, so
    /// the privacy service is then switched on with the privacy operation.
    /// </summary>
    /// <param name="target">The account and the domain.</param>
    /// <param name="whoisPrivacy">Whether the registration asked for privacy.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the service is as asked.</returns>
    /// <exception cref="EnomApiException">The privacy service could not be put in the wanted state.</exception>
    private async Task EnsurePrivacyAsync(EnomTarget target, bool whoisPrivacy, CancellationToken ct)
    {
        if (!whoisPrivacy)
        {
            return;
        }

        var result = await _privacy.EnsureAsync(target, true, ct);
        if (!result.Succeeded(out _, out var refusal))
        {
            throw new EnomApiException(EnomApiFault.FollowUpRefused, EnomCommand.PurchaseServices, refusal: refusal);
        }
    }
}
