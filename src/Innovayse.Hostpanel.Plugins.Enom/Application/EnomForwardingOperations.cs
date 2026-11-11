using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Enom.Application.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// E-mail forwarding of a domain. Enom replaces the whole list of rules at a time, so every change reads the rules,
/// changes the list and writes it back. Forwarding works only for a domain that uses Enom's nameservers.
/// </summary>
internal sealed class EnomForwardingOperations
{
    /// <summary>The calls to Enom about nameservers, which say whether Enom hosts the zone.</summary>
    private readonly IEnomNameserverApi _nameservers;

    /// <summary>The calls to Enom about forwarding rules.</summary>
    private readonly IEnomForwardingApi _forwarding;

    /// <summary>The calls that switch the forwarding service on and off.</summary>
    private readonly IEnomServiceApi _services;

    /// <summary>Initializes the operations.</summary>
    /// <param name="nameservers">The calls to Enom about nameservers.</param>
    /// <param name="forwarding">The calls to Enom about forwarding rules.</param>
    /// <param name="services">The calls that switch the forwarding service on and off.</param>
    public EnomForwardingOperations(
        IEnomNameserverApi nameservers,
        IEnomForwardingApi forwarding,
        IEnomServiceApi services)
    {
        _nameservers = nameservers;
        _forwarding = forwarding;
        _services = services;
    }

    /// <summary>Switches e-mail forwarding of a domain.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Done, already applied, not found, not supported for a domain Enom does not host, or a refusal.
    /// </returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<OperationResult<RegistrarRefusalReason>> SetEmailForwardingAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(context.Connection, context.Domain, out var target, out var fault))
        {
            return EnomResults.Fault(fault);
        }

        var hosted = await RequireHostedAsync(target, ct);
        if (hosted is not null)
        {
            return hosted;
        }

        return await EnomSwitches.ApplyAsync(
            async () =>
            {
                var state = await _forwarding.GetForwardingAsync(target.Account, target.Name, ct);
                return state.Map(forwarding => new EnomFlag(forwarding.Enabled));
            },
            () => context.Enabled
                ? _services.EnableAsync(target.Account, target.Name, EnomService.EmailForwarding, ct)
                : _services.DisableAsync(target.Account, target.Name, EnomService.EmailForwarding, ct),
            context.Enabled);
    }

    /// <summary>Adds a rule, unless the domain already has it.</summary>
    /// <param name="context">The account, the domain and the rule.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Done, already applied, not found, not supported or a refusal; a source that already forwards elsewhere is
    /// refused.
    /// </returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<OperationResult<RegistrarRefusalReason>> AddEmailForwardingRuleAsync(
        RegistrarEmailForwardingRuleContext context,
        CancellationToken ct)
    {
        return await ChangeAsync(
            context.Connection,
            context.Domain,
            context.Rule.Source,
            context.Rule.Destination,
            (rules, alias, destination) =>
            {
                var existing = rules.FirstOrDefault(rule => rule.Alias == alias);
                if (existing is null)
                {
                    return new EnomRuleChange(
                        EnomRuleChangeKind.Write,
                        [.. rules, new EnomForwardingRule(alias, destination)]);
                }

                return string.Equals(existing.Destination, destination, StringComparison.OrdinalIgnoreCase)
                    ? new EnomRuleChange(EnomRuleChangeKind.AlreadyApplied, rules)
                    : new EnomRuleChange(EnomRuleChangeKind.Refuse, rules);
            },
            ct);
    }

    /// <summary>Changes the destination of the rule that has the given source.</summary>
    /// <param name="context">The account, the domain and the rule with its new destination.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Done, already applied, not found for a rule the domain does not hold, not supported or a refusal.
    /// </returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<OperationResult<RegistrarRefusalReason>> UpdateEmailForwardingRuleAsync(
        RegistrarEmailForwardingRuleContext context,
        CancellationToken ct)
    {
        return await ChangeAsync(
            context.Connection,
            context.Domain,
            context.Rule.Source,
            context.Rule.Destination,
            (rules, alias, destination) =>
            {
                var index = rules.ToList().FindIndex(rule => rule.Alias == alias);
                if (index < 0)
                {
                    return new EnomRuleChange(EnomRuleChangeKind.NotFound, rules);
                }

                if (string.Equals(rules[index].Destination, destination, StringComparison.OrdinalIgnoreCase))
                {
                    return new EnomRuleChange(EnomRuleChangeKind.AlreadyApplied, rules);
                }

                var changed = rules.ToList();
                changed[index] = new EnomForwardingRule(alias, destination);
                return new EnomRuleChange(EnomRuleChangeKind.Write, changed);
            },
            ct);
    }

    /// <summary>Removes the rule that has the given source. A rule that is already gone is a success.</summary>
    /// <param name="context">The account, the domain and the source of the rule.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, already applied, not found for a domain Enom does not hold, not supported or a refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<OperationResult<RegistrarRefusalReason>> DeleteEmailForwardingRuleAsync(
        RegistrarEmailForwardingRemovalContext context,
        CancellationToken ct)
    {
        return await ChangeAsync(
            context.Connection,
            context.Domain,
            context.Source,
            null,
            (rules, alias, _) =>
            {
                var kept = rules.Where(rule => rule.Alias != alias).ToList();
                return kept.Count == rules.Count
                    ? new EnomRuleChange(EnomRuleChangeKind.AlreadyApplied, rules)
                    : new EnomRuleChange(EnomRuleChangeKind.Write, kept);
            },
            ct);
    }

    /// <summary>
    /// The steps every rule change shares: address the domain, read the rules, decide, and write the list back.
    /// </summary>
    /// <param name="connection">The registrar account.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="source">The source address of the rule.</param>
    /// <param name="destination">The destination address, or <see langword="null"/> for a removal.</param>
    /// <param name="decide">Decides what to do given the rules, the mailbox name and the destination.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The result of the change.</returns>
    private async Task<OperationResult<RegistrarRefusalReason>> ChangeAsync(
        RegistrarConnection connection,
        RegistrarDomain domain,
        string source,
        string? destination,
        Func<IReadOnlyList<EnomForwardingRule>, string, string, EnomRuleChange> decide,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(connection, domain, out var target, out var fault))
        {
            return EnomResults.Fault(fault);
        }

        if (!EnomForwardingAddresses.TryAlias(source, target.Name, out var alias)
            || (destination is not null && !EnomForwardingAddresses.IsDestination(destination)))
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.Other);
        }

        var hosted = await RequireHostedAsync(target, ct);
        if (hosted is not null)
        {
            return hosted;
        }

        var read = await _forwarding.GetForwardingAsync(target.Account, target.Name, ct);
        if (!read.Succeeded(out var state, out var readFailure))
        {
            return EnomResults.Failure(readFailure);
        }

        var change = decide(state.Rules, alias, destination?.Trim() ?? string.Empty);
        switch (change.Kind)
        {
            case EnomRuleChangeKind.AlreadyApplied:
                return OperationResult<RegistrarRefusalReason>.AlreadyDone();
            case EnomRuleChangeKind.NotFound:
                return OperationResult<RegistrarRefusalReason>.NotFound();
            case EnomRuleChangeKind.Refuse:
                return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.Other);
            case EnomRuleChangeKind.Write:
                var written = await _forwarding.SetRulesAsync(target.Account, target.Name, change.Rules, ct);
                return written.Succeeded(out var writeFailure)
                    ? OperationResult<RegistrarRefusalReason>.Done()
                    : EnomResults.Failure(writeFailure);
            default:
                throw new ArgumentOutOfRangeException(nameof(change), change.Kind, "Not a change the plugin knows.");
        }
    }

    /// <summary>Checks that the domain exists and uses Enom's nameservers, which forwarding needs.</summary>
    /// <param name="target">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns><see langword="null"/> when forwarding can go on, otherwise the result to answer instead.</returns>
    private async Task<OperationResult<RegistrarRefusalReason>?> RequireHostedAsync(
        EnomTarget target,
        CancellationToken ct)
    {
        var nameservers = await _nameservers.GetNameserversAsync(target.Account, target.Name, ct);
        if (!nameservers.Succeeded(out var held, out var failure))
        {
            return EnomResults.Failure(failure);
        }

        return held.UsesEnomDns ? null : OperationResult<RegistrarRefusalReason>.NotSupported();
    }
}
