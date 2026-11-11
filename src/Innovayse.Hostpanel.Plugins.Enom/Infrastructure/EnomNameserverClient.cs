using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>Talks to Enom about the nameservers of a domain.</summary>
internal sealed class EnomNameserverClient : IEnomNameserverApi
{
    /// <summary>Sends the commands.</summary>
    private readonly EnomTransport _transport;

    /// <summary>Initializes the client.</summary>
    /// <param name="transport">Sends the commands.</param>
    public EnomNameserverClient(EnomTransport transport)
    {
        _transport = transport;
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<EnomNameservers>> GetNameserversAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct)
    {
        var envelope = await _transport.SendAsync(account, EnomCommand.GetDns, EnomQueries.For(name), ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer<EnomNameservers>.Failed(kind);
        }

        var servers = envelope.Body.Sections(EnomElements.Dns)
            .Select(section => section.Value())
            .OfType<string>()
            .Select(server => server.ToLowerInvariant())
            .ToList();
        var usesEnom = string.Equals(
            envelope.Body.Text(EnomElements.UseDns),
            EnomParameters.DefaultDns,
            StringComparison.OrdinalIgnoreCase);
        return EnomAnswer<EnomNameservers>.Ok(new EnomNameservers(usesEnom, servers));
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer> SetNameserversAsync(
        EnomAccount account,
        EnomDomainName name,
        IReadOnlyList<string> servers,
        CancellationToken ct)
    {
        var query = EnomQueries.For(name);
        for (var index = 0; index < servers.Count; index++)
        {
            query.Add(
                EnomQueries.Numbered(EnomParameters.NameserverPrefix, EnomParameters.FirstIndex + index),
                servers[index]);
        }

        var envelope = await _transport.SendAsync(account, EnomCommand.ModifyNs, query, ct);
        return envelope.Failure is { } kind ? EnomAnswer.Failed(kind) : EnomAnswer.Ok();
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer> UseEnomNameserversAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct)
    {
        var query = EnomQueries.For(name).Add(EnomParameters.UseDns, EnomParameters.DefaultDns);
        var envelope = await _transport.SendAsync(account, EnomCommand.ModifyNs, query, ct);
        return envelope.Failure is { } kind ? EnomAnswer.Failed(kind) : EnomAnswer.Ok();
    }
}
