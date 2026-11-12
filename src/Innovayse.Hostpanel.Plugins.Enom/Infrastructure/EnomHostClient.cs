using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>Talks to Enom about the host records of a zone.</summary>
internal sealed class EnomHostClient : IEnomHostApi
{
    /// <summary>Sends the commands.</summary>
    private readonly EnomTransport _transport;

    /// <summary>Initializes the client.</summary>
    /// <param name="transport">Sends the commands.</param>
    public EnomHostClient(EnomTransport transport)
    {
        _transport = transport;
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<IReadOnlyList<EnomHostRecord>>> GetHostsAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct)
    {
        var envelope = await _transport.SendAsync(account, EnomCommand.GetHosts, EnomQueries.For(name), ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer<IReadOnlyList<EnomHostRecord>>.Failed(kind);
        }

        var records = new List<EnomHostRecord>();
        foreach (var host in envelope.Body.Sections(EnomElements.Host))
        {
            // A record of a type the plugin does not know cannot be written back, and writing the zone without it would
            // delete it.
            if (!EnomWireNames.TryHostType(host.RequiredText(EnomElements.HostType), out var type))
            {
                throw new EnomApiException(EnomApiFault.UnknownValue, EnomCommand.GetHosts);
            }

            records.Add(new EnomHostRecord(
                type,
                host.RequiredText(EnomElements.HostName),
                host.RequiredText(EnomElements.HostAddress),
                type == EnomHostType.Mx ? host.Integer(EnomElements.HostPreference) : null));
        }

        return EnomAnswer<IReadOnlyList<EnomHostRecord>>.Ok(records);
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer> SetHostsAsync(
        EnomAccount account,
        EnomDomainName name,
        IReadOnlyList<EnomHostRecord> records,
        CancellationToken ct)
    {
        var query = EnomQueries.For(name);
        for (var index = 0; index < records.Count; index++)
        {
            var number = EnomParameters.FirstIndex + index;
            query
                .Add(EnomQueries.Numbered(EnomParameters.HostNamePrefix, number), records[index].Name)
                .Add(
                    EnomQueries.Numbered(EnomParameters.RecordTypePrefix, number),
                    EnomWireNames.HostType(records[index].Type))
                .Add(EnomQueries.Numbered(EnomParameters.AddressPrefix, number), records[index].Address);
            if (records[index].Preference is { } preference)
            {
                query.Add(EnomQueries.Numbered(EnomParameters.MxPreferencePrefix, number), preference);
            }
        }

        var envelope = await _transport.SendAsync(account, EnomCommand.SetHosts, query, ct);
        return envelope.Failure is { } kind ? EnomAnswer.Failed(kind) : EnomAnswer.Ok();
    }
}
