using System.Globalization;
using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>Talks to Enom about the list of the domains of the account.</summary>
internal sealed class EnomPortfolioClient : IEnomPortfolioApi
{
    /// <summary>Sends the commands.</summary>
    private readonly EnomTransport _transport;

    /// <summary>Initializes the client.</summary>
    /// <param name="transport">Sends the commands.</param>
    public EnomPortfolioClient(EnomTransport transport)
    {
        _transport = transport;
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<EnomDomainPage>> GetDomainsAsync(
        EnomAccount account,
        int start,
        CancellationToken ct)
    {
        var query = new EnomQuery()
            .Add(EnomParameters.Start, start.ToString(CultureInfo.InvariantCulture))
            .Add(EnomParameters.Display, EnomLimits.ListPageSize.ToString(CultureInfo.InvariantCulture));
        var envelope = await _transport.SendAsync(account, EnomCommand.GetDomains, query, ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer<EnomDomainPage>.Failed(kind);
        }

        var entries = envelope.Body.Section(EnomElements.DomainList)?.Sections(EnomElements.ListedDomain) ?? [];
        var domains = new List<EnomListedDomain>();
        foreach (var entry in entries)
        {
            var full = $"{entry.RequiredText(EnomElements.ListedSld)}.{entry.RequiredText(EnomElements.ListedTld)}";
            if (EnomDomainName.TryParse(full, out var name))
            {
                domains.Add(new EnomListedDomain(name, entry.Date(EnomElements.ExpirationDate)));
            }
        }

        return EnomAnswer<EnomDomainPage>.Ok(new EnomDomainPage(domains, NextStart(envelope.Body, start, entries.Count)));
    }

    /// <summary>
    /// Works out where the next page begins. A list that moves no further than the page just read would make the host
    /// ask for the same page for ever, so it is an unreadable answer.
    /// </summary>
    /// <param name="body">The answer.</param>
    /// <param name="start">The position the page just read began at.</param>
    /// <param name="read">How many entries the page held, including those the plugin cannot address.</param>
    /// <returns>The position of the next page, or <see langword="null"/> when this was the last one.</returns>
    /// <exception cref="EnomApiException">The next position does not lie beyond the page just read.</exception>
    private static int? NextStart(EnomReader body, int start, int read)
    {
        var next = body.Integer(EnomElements.NextRecords);
        if (read == 0 || next is null or 0)
        {
            return null;
        }

        return next > start
            ? next
            : throw new EnomApiException(EnomApiFault.Malformed, EnomCommand.GetDomains);
    }
}
