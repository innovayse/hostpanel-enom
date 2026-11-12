using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>One transfer order of a domain, as Enom lists the orders.</summary>
/// <param name="Id">Enom's number of the order; a later order has a larger number.</param>
/// <param name="Status">Where the order stands.</param>
internal sealed record EnomTransferOrder(long Id, EnomTransferStatus Status);
