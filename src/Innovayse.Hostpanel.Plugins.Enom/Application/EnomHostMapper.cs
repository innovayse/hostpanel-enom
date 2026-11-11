using System.Diagnostics.CodeAnalysis;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// Converts a DNS record between the host's shape and Enom's host record, the one place the two meet.
/// </summary>
internal static class EnomHostMapper
{
    /// <summary>
    /// The time to live reported for every record: Enom keeps no per record value that the API shows.
    /// </summary>
    public const int UnreportedTtl = 0;

    /// <summary>
    /// The character that ends a fully qualified name; Enom reads a name without it as relative to the zone.
    /// </summary>
    private const char RootDot = '.';

    /// <summary>Converts the host's record to a host record for Enom.</summary>
    /// <param name="record">The record as the host knows it.</param>
    /// <param name="converted">The host record, set when this returns <see langword="true"/>.</param>
    /// <returns>
    /// <see langword="true"/> for a record of a type Enom's host records can hold, with a host name and a value; the
    /// types
    /// NS and SRV are not host records at Enom and give <see langword="false"/>, as does a blank host or value.
    /// </returns>
    public static bool TryToEnom(RegistrarDnsRecord record, [NotNullWhen(true)] out EnomHostRecord? converted)
    {
        converted = null;
        var type = record.Type switch
        {
            RegistrarDnsRecordType.A => EnomHostType.A,
            RegistrarDnsRecordType.Aaaa => EnomHostType.Aaaa,
            RegistrarDnsRecordType.Cname => EnomHostType.Cname,
            RegistrarDnsRecordType.Mx => EnomHostType.Mx,
            RegistrarDnsRecordType.Txt => EnomHostType.Txt,
            _ => (EnomHostType?)null,
        };
        if (type is not { } hostType
            || string.IsNullOrWhiteSpace(record.Host)
            || string.IsNullOrWhiteSpace(record.Value)
            || record.Priority < 0)
        {
            return false;
        }

        var value = record.Value.Trim();
        if (hostType is EnomHostType.Cname or EnomHostType.Mx && value.Contains(RootDot) && !value.EndsWith(RootDot))
        {
            // Enom reads a name without the closing dot as relative to the zone, so a full name needs it.
            value += RootDot;
        }

        converted = new EnomHostRecord(
            hostType,
            record.Host.Trim(),
            value,
            hostType == EnomHostType.Mx ? record.Priority : null);
        return true;
    }

    /// <summary>Converts a host record to the host's shape.</summary>
    /// <param name="record">The record Enom holds.</param>
    /// <returns>
    /// The record, or <see langword="null"/> for a type of record the host's contract has no name for.
    /// </returns>
    public static RegistrarDnsRecord? ToHost(EnomHostRecord record)
    {
        var type = record.Type switch
        {
            EnomHostType.A => RegistrarDnsRecordType.A,
            EnomHostType.Aaaa => RegistrarDnsRecordType.Aaaa,
            EnomHostType.Cname => RegistrarDnsRecordType.Cname,
            EnomHostType.Mx => RegistrarDnsRecordType.Mx,
            EnomHostType.Txt => RegistrarDnsRecordType.Txt,
            _ => (RegistrarDnsRecordType?)null,
        };
        return type is { } recordType
            ? new RegistrarDnsRecord(null, recordType, record.Name, record.Address, UnreportedTtl, record.Preference)
            : null;
    }
}
