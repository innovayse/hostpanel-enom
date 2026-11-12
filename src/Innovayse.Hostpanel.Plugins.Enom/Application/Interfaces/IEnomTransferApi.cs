using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;

/// <summary>The calls to Enom about transferring domains in and out.</summary>
internal interface IEnomTransferApi
{
    /// <summary>Creates an order that transfers a domain in.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="transfer">What to transfer.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success or the recognised refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer> CreateAsync(EnomAccount account, EnomTransferPurchase transfer, CancellationToken ct);

    /// <summary>Lists the transfer orders of a domain, in any order.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The orders, an empty list when the domain has none.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on, including a status the plugin does not
    /// know.
    /// </exception>
    Task<EnomAnswer<IReadOnlyList<EnomTransferOrder>>> GetOrdersAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct);

    /// <summary>Cancels a transfer order the registry has not processed yet.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="orderId">Enom's number of the order.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success or the recognised refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer> CancelAsync(EnomAccount account, long orderId, CancellationToken ct);

    /// <summary>
    /// Creates a new authorization code for a domain and mails it to the registrant, which is how Enom hands the code
    /// over.
    /// </summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success or the recognised refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer> SendAuthorizationAsync(EnomAccount account, EnomDomainName name, CancellationToken ct);
}
