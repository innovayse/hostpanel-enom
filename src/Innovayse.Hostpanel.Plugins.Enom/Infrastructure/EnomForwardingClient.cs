using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>Talks to Enom about the e-mail forwarding rules of a domain.</summary>
internal sealed class EnomForwardingClient : IEnomForwardingApi
{
    /// <summary>Sends the commands.</summary>
    private readonly EnomTransport _transport;

    /// <summary>Initializes the client.</summary>
    /// <param name="transport">Sends the commands.</param>
    public EnomForwardingClient(EnomTransport transport)
    {
        _transport = transport;
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<EnomForwarding>> GetForwardingAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct)
    {
        var envelope = await _transport.SendAsync(account, EnomCommand.GetForwarding, EnomQueries.For(name), ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer<EnomForwarding>.Failed(kind);
        }

        var rules = envelope.Body.Sections(EnomElements.ForwardingRule).Select(ReadRule).ToList();
        return EnomAnswer<EnomForwarding>.Ok(
            new EnomForwarding(envelope.Body.RequiredFlag(EnomElements.EmailForwardingEnabled), rules));
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer> SetRulesAsync(
        EnomAccount account,
        EnomDomainName name,
        IReadOnlyList<EnomForwardingRule> rules,
        CancellationToken ct)
    {
        var query = EnomQueries.For(name);
        for (var index = 0; index < rules.Count; index++)
        {
            var number = EnomParameters.FirstIndex + index;
            query
                .Add(EnomQueries.Numbered(EnomParameters.AddressPrefix, number), rules[index].Alias)
                .Add(EnomQueries.Numbered(EnomParameters.ForwardToPrefix, number), rules[index].Destination);
        }

        var envelope = await _transport.SendAsync(account, EnomCommand.Forwarding, query, ct);
        return envelope.Failure is { } kind ? EnomAnswer.Failed(kind) : EnomAnswer.Ok();
    }

    /// <summary>Reads one forwarding rule of the answer.</summary>
    /// <param name="rule">The element of the rule.</param>
    /// <returns>The rule, with the mailbox name in lower case.</returns>
    private static EnomForwardingRule ReadRule(EnomReader rule)
    {
        return new EnomForwardingRule(
            rule.RequiredText(EnomElements.Alias).ToLowerInvariant(),
            rule.RequiredText(EnomElements.ForwardTo));
    }
}
