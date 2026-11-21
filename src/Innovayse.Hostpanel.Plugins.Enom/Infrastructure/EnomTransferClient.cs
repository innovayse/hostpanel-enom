using System.Globalization;
using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>Talks to Enom about transfers of domains in and out.</summary>
internal sealed class EnomTransferClient : IEnomTransferApi
{
    /// <summary>The number of domains in the one order the plugin creates.</summary>
    private const int DomainsPerOrder = 1;

    /// <summary>Sends the commands.</summary>
    private readonly EnomTransport _transport;

    /// <summary>Initializes the client.</summary>
    /// <param name="transport">Sends the commands.</param>
    public EnomTransferClient(EnomTransport transport)
    {
        _transport = transport;
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer> CreateAsync(EnomAccount account, EnomTransferPurchase transfer, CancellationToken ct)
    {
        var query = new EnomQuery()
            .Add(EnomParameters.OrderType, EnomParameters.AutoVerification)
            .Add(EnomParameters.DomainCount, DomainsPerOrder)
            .Add(EnomParameters.FirstSld, transfer.Name.Sld)
            .Add(EnomParameters.FirstTld, transfer.Name.Tld)
            .Add(EnomParameters.FirstAuthInfo, transfer.AuthorizationCode)
            .AddFlag(EnomParameters.Lock, true)
            .AddContact(EnomParameters.RegistrantPrefix, transfer.Registrant)
            .AddRoles(transfer.Roles)
            .AddExtendedAttributes(transfer.ExtendedAttributes);
        var envelope = await _transport.SendAsync(account, EnomCommand.TpCreateOrder, query, ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer.Failed(kind);
        }

        // An order without a number was not created, whatever else the answer says.
        _ = envelope.Body.RequiredNumber(EnomElements.TransferOrderId);
        return EnomAnswer.Ok();
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<IReadOnlyList<EnomTransferOrder>>> GetOrdersAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct)
    {
        var envelope = await _transport.SendAsync(account, EnomCommand.TpGetOrdersByDomain, EnomQueries.For(name), ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer<IReadOnlyList<EnomTransferOrder>>.Failed(kind);
        }

        var orders = new List<EnomTransferOrder>();
        foreach (var order in envelope.Body.Sections(EnomElements.TransferOrder))
        {
            var status = (EnomTransferStatus)order.RequiredNumber(EnomElements.StatusId);
            if (!Enum.IsDefined(status))
            {
                throw new EnomApiException(EnomApiFault.UnknownValue, EnomCommand.TpGetOrdersByDomain);
            }

            orders.Add(new EnomTransferOrder(order.RequiredNumber(EnomElements.TransferOrderId), status));
        }

        return EnomAnswer<IReadOnlyList<EnomTransferOrder>>.Ok(orders);
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer> CancelAsync(EnomAccount account, long orderId, CancellationToken ct)
    {
        var query = new EnomQuery().Add(EnomParameters.TransferOrderId, orderId.ToString(CultureInfo.InvariantCulture));
        var envelope = await _transport.SendAsync(account, EnomCommand.TpCancelOrder, query, ct);
        return envelope.Failure is { } kind ? EnomAnswer.Failed(kind) : EnomAnswer.Ok();
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer> SendAuthorizationAsync(EnomAccount account, EnomDomainName name, CancellationToken ct)
    {
        var query = EnomQueries.For(name)
            .Add(EnomParameters.EmailEpp, EnomParameters.True)
            .Add(EnomParameters.RunSynchAuthInfo, EnomParameters.True);
        var envelope = await _transport.SendAsync(account, EnomCommand.SynchAuthInfo, query, ct);
        return envelope.Failure is { } kind ? EnomAnswer.Failed(kind) : EnomAnswer.Ok();
    }
}
