using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>The nameservers of a domain, and the switch that makes Enom host its zone.</summary>
internal sealed class EnomNameserverOperations
{
    /// <summary>The calls to Enom about nameservers.</summary>
    private readonly IEnomNameserverApi _nameservers;

    /// <summary>Initializes the operations.</summary>
    /// <param name="nameservers">The calls to Enom about nameservers.</param>
    public EnomNameserverOperations(IEnomNameserverApi nameservers)
    {
        _nameservers = nameservers;
    }

    /// <summary>Replaces the nameservers of a domain, unless it already has exactly this list.</summary>
    /// <param name="context">The account, the domain and the complete list.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, already applied, not found or a refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<OperationResult<RegistrarRefusalReason>> SetNameserversAsync(
        RegistrarNameserversContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(context.Connection, context.Domain, out var target, out var fault))
        {
            return EnomResults.Fault(fault);
        }

        var wanted = new List<string>();
        foreach (var server in context.Nameservers)
        {
            if (!EnomDomainName.TryParse(server, out var parsed))
            {
                return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.NameserverInvalid);
            }

            wanted.Add(parsed.Full);
        }

        if (wanted.Count is 0 || wanted.Count > EnomLimits.MaxNameservers)
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.NameserverInvalid);
        }

        var current = await _nameservers.GetNameserversAsync(target.Account, target.Name, ct);
        if (!current.Succeeded(out var held, out var readFailure))
        {
            return EnomResults.Failure(readFailure);
        }

        if (held.Servers.SequenceEqual(wanted, StringComparer.OrdinalIgnoreCase))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var written = await _nameservers.SetNameserversAsync(target.Account, target.Name, wanted, ct);
        return written.Succeeded(out var writeFailure)
            ? OperationResult<RegistrarRefusalReason>.Done()
            : EnomResults.Failure(writeFailure);
    }

    /// <summary>Switches DNS management: whether Enom hosts the zone of the domain.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Done or already applied for the switch on, already applied for the switch off on a domain Enom does not host,
    /// not
    /// supported for the switch off on a domain Enom hosts (Enom has no separate off: the host must name the
    /// nameservers
    /// the domain moves to), not found or a refusal.
    /// </returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<OperationResult<RegistrarRefusalReason>> SetDnsManagementAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(context.Connection, context.Domain, out var target, out var fault))
        {
            return EnomResults.Fault(fault);
        }

        var current = await _nameservers.GetNameserversAsync(target.Account, target.Name, ct);
        if (!current.Succeeded(out var held, out var readFailure))
        {
            return EnomResults.Failure(readFailure);
        }

        if (held.UsesEnomDns == context.Enabled)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        if (!context.Enabled)
        {
            return OperationResult<RegistrarRefusalReason>.NotSupported();
        }

        var written = await _nameservers.UseEnomNameserversAsync(target.Account, target.Name, ct);
        return written.Succeeded(out var writeFailure)
            ? OperationResult<RegistrarRefusalReason>.Done()
            : EnomResults.Failure(writeFailure);
    }
}
