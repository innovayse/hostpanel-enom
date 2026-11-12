using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>Talks to Enom about the value added services of a domain.</summary>
internal sealed class EnomServiceClient : IEnomServiceApi
{
    /// <summary>Sends the commands.</summary>
    private readonly EnomTransport _transport;

    /// <summary>Initializes the client.</summary>
    /// <param name="transport">Sends the commands.</param>
    public EnomServiceClient(EnomTransport transport)
    {
        _transport = transport;
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer> PurchasePrivacyAsync(EnomAccount account, EnomDomainName name, CancellationToken ct)
    {
        // The service renews itself: a privacy service that lapsed in silence would expose the registrant.
        var query = EnomQueries.For(name)
            .Add(EnomParameters.Service, EnomWireNames.Service(EnomService.WhoisPrivacy))
            .Add(EnomParameters.NumYears, EnomParameters.ServiceYears)
            .AddFlag(EnomParameters.RenewName, true);
        var envelope = await _transport.SendAsync(account, EnomCommand.PurchaseServices, query, ct);
        return envelope.Failure is { } kind ? EnomAnswer.Failed(kind) : EnomAnswer.Ok();
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer> EnableAsync(
        EnomAccount account,
        EnomDomainName name,
        EnomService service,
        CancellationToken ct)
    {
        var query = EnomQueries.For(name).Add(EnomParameters.Service, EnomWireNames.Service(service));
        var envelope = await _transport.SendAsync(account, EnomCommand.EnableServices, query, ct);
        return envelope.Failure is { } kind ? EnomAnswer.Failed(kind) : EnomAnswer.Ok();
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer> DisableAsync(
        EnomAccount account,
        EnomDomainName name,
        EnomService service,
        CancellationToken ct)
    {
        var query = EnomQueries.For(name).Add(EnomParameters.Service, EnomWireNames.Service(service));
        var envelope = await _transport.SendAsync(account, EnomCommand.DisableServices, query, ct);
        return envelope.Failure is { } kind ? EnomAnswer.Failed(kind) : EnomAnswer.Ok();
    }
}
