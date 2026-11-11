using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// The DNS records of a zone Enom hosts. Enom replaces a whole zone at a time, so every change reads the zone, changes
/// the
/// list and writes the list back. Records are found by type, host and value and never by an id, because Enom hands out
/// new
/// ids whenever it rewrites a zone, so an id the host kept would point at the wrong record.
/// </summary>
internal sealed class EnomHostOperations
{
    /// <summary>The calls to Enom about nameservers, which say whether Enom hosts the zone.</summary>
    private readonly IEnomNameserverApi _nameservers;

    /// <summary>The calls to Enom about host records.</summary>
    private readonly IEnomHostApi _hosts;

    /// <summary>Initializes the operations.</summary>
    /// <param name="nameservers">The calls to Enom about nameservers.</param>
    /// <param name="hosts">The calls to Enom about host records.</param>
    public EnomHostOperations(IEnomNameserverApi nameservers, IEnomHostApi hosts)
    {
        _nameservers = nameservers;
        _hosts = hosts;
    }

    /// <summary>Reads the records of the zone, those of the types the host knows.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The records, not supported when Enom does not host the zone, not found or a refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<ValueResult<IReadOnlyList<RegistrarDnsRecord>, RegistrarRefusalReason>> GetDnsRecordsAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(context.Connection, context.Domain, out var target, out var fault))
        {
            return EnomResults.Fault<IReadOnlyList<RegistrarDnsRecord>>(fault);
        }

        var zone = await LoadAsync(target, ct);
        if (zone.Records is not { } records)
        {
            return zone.ToValue<IReadOnlyList<RegistrarDnsRecord>>();
        }

        IReadOnlyList<RegistrarDnsRecord> shown = records
            .Select(EnomHostMapper.ToHost)
            .OfType<RegistrarDnsRecord>()
            .ToList();
        return ValueResult<IReadOnlyList<RegistrarDnsRecord>, RegistrarRefusalReason>.Done(shown);
    }

    /// <summary>Adds a record, unless the zone already has it.</summary>
    /// <param name="context">The account, the domain and the record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, already applied, not supported, not found or a refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<OperationResult<RegistrarRefusalReason>> AddDnsRecordAsync(
        RegistrarDnsRecordContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(context.Connection, context.Domain, out var target, out var fault))
        {
            return EnomResults.Fault(fault);
        }

        if (!EnomHostMapper.TryToEnom(context.Record, out var added))
        {
            return Unwritable(context.Record);
        }

        var zone = await LoadAsync(target, ct);
        if (zone.Records is not { } records)
        {
            return zone.ToAction();
        }

        if (records.Any(added.Matches))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        return await WriteAsync(target, [.. records, added], ct);
    }

    /// <summary>Changes a record, unless the zone already holds the new content.</summary>
    /// <param name="context">The account, the domain, the record as it is now and the content it should have.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Done, already applied, not found for a record the zone does not hold, not supported or a refusal.
    /// </returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<OperationResult<RegistrarRefusalReason>> UpdateDnsRecordAsync(
        RegistrarDnsRecordUpdateContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(context.Connection, context.Domain, out var target, out var fault))
        {
            return EnomResults.Fault(fault);
        }

        if (!EnomHostMapper.TryToEnom(context.Updated, out var updated))
        {
            return Unwritable(context.Updated);
        }

        var zone = await LoadAsync(target, ct);
        if (zone.Records is not { } records)
        {
            return zone.ToAction();
        }

        var found = EnomHostMapper.TryToEnom(context.Current, out var current)
            ? records.ToList().FindIndex(current.Matches)
            : -1;
        if (found < 0)
        {
            return records.Any(updated.Matches)
                ? OperationResult<RegistrarRefusalReason>.AlreadyDone()
                : OperationResult<RegistrarRefusalReason>.NotFound();
        }

        if (records[found].Matches(updated))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var changed = records.ToList();
        changed[found] = updated;
        return await WriteAsync(target, changed, ct);
    }

    /// <summary>Removes a record. A record that is already gone is a success.</summary>
    /// <param name="context">The account, the domain and the record.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Done, already applied, not supported, not found for a domain Enom does not hold, or a refusal.
    /// </returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<OperationResult<RegistrarRefusalReason>> DeleteDnsRecordAsync(
        RegistrarDnsRecordRemovalContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(context.Connection, context.Domain, out var target, out var fault))
        {
            return EnomResults.Fault(fault);
        }

        if (!EnomHostMapper.TryToEnom(context.Record, out var removed))
        {
            return Unwritable(context.Record);
        }

        var zone = await LoadAsync(target, ct);
        if (zone.Records is not { } records)
        {
            return zone.ToAction();
        }

        var kept = records.Where(record => !record.Matches(removed)).ToList();
        return kept.Count == records.Count
            ? OperationResult<RegistrarRefusalReason>.AlreadyDone()
            : await WriteAsync(target, kept, ct);
    }

    /// <summary>Loads the zone of a domain, once the domain is known to exist and to be hosted by Enom.</summary>
    /// <param name="target">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The zone, or why it could not be loaded.</returns>
    private async Task<EnomZoneLoad> LoadAsync(EnomTarget target, CancellationToken ct)
    {
        var nameservers = await _nameservers.GetNameserversAsync(target.Account, target.Name, ct);
        if (!nameservers.Succeeded(out var held, out var nameserverFailure))
        {
            return EnomZoneLoad.Failed(nameserverFailure);
        }

        if (!held.UsesEnomDns)
        {
            return EnomZoneLoad.NotHosted();
        }

        var hosts = await _hosts.GetHostsAsync(target.Account, target.Name, ct);
        return hosts.Succeeded(out var records, out var hostFailure)
            ? EnomZoneLoad.Loaded(records)
            : EnomZoneLoad.Failed(hostFailure);
    }

    /// <summary>Writes the complete list of records back to the zone.</summary>
    /// <param name="target">The account and the domain.</param>
    /// <param name="records">The records the zone should hold.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, or a refusal.</returns>
    private async Task<OperationResult<RegistrarRefusalReason>> WriteAsync(
        EnomTarget target,
        IReadOnlyList<EnomHostRecord> records,
        CancellationToken ct)
    {
        if (records.Count > EnomLimits.MaxHostRecords)
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.DnsRecordInvalid);
        }

        var written = await _hosts.SetHostsAsync(target.Account, target.Name, records, ct);
        return written.Succeeded(out var failure)
            ? OperationResult<RegistrarRefusalReason>.Done()
            : EnomResults.Failure(failure, RegistrarRefusalReason.DnsRecordInvalid);
    }

    /// <summary>
    /// Answers for a record that cannot be a host record at Enom: a type Enom keeps elsewhere, or a record with no host
    /// or value.
    /// </summary>
    /// <param name="record">The record.</param>
    /// <returns>Not supported for the types NS and SRV, otherwise a refusal.</returns>
    private static OperationResult<RegistrarRefusalReason> Unwritable(RegistrarDnsRecord record)
    {
        return record.Type is RegistrarDnsRecordType.Ns or RegistrarDnsRecordType.Srv
            ? OperationResult<RegistrarRefusalReason>.NotSupported()
            : OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.DnsRecordInvalid);
    }
}
