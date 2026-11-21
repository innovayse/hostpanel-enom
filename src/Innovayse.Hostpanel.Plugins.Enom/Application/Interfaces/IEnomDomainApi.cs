using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;

/// <summary>
/// The calls to Enom about a domain as a whole. Every call answers a value or one of the recognised final refusals; a
/// failure to get any usable answer is an <see cref="EnomApiException"/>, because then the plugin does not know what
/// happened.
/// </summary>
internal interface IEnomDomainApi
{
    /// <summary>Checks whether a domain name can be registered, with the limits of its top level domain.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>What the check found.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer<EnomAvailability>> CheckAsync(EnomAccount account, EnomDomainName name, CancellationToken ct);

    /// <summary>Reads a domain the account holds and has registered.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The domain, or a refusal of kind domain not held when the account does not hold it.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer<EnomDomainInfo>> GetInfoAsync(EnomAccount account, EnomDomainName name, CancellationToken ct);

    /// <summary>
    /// Reads how far the registration of a name has come in the account. A name with no trace is not an error.
    /// </summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The registration state, or a refusal of kind domain not held when Enom answers that the name is not in the
    /// account.
    /// </returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer<EnomRegistrationState>> GetRegistrationAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct);

    /// <summary>
    /// Registers a domain in real time. It is never queued: a queued order has no answer the plugin can follow.
    /// </summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="purchase">What to register.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The order Enom accepted.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer<EnomOrder>> PurchaseAsync(EnomAccount account, EnomPurchase purchase, CancellationToken ct);

    /// <summary>Renews a domain in real time.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="years">The number of years to add.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>What Enom reports of the renewal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer<EnomExtension>> ExtendAsync(
        EnomAccount account,
        EnomDomainName name,
        int years,
        CancellationToken ct);

    /// <summary>Reads the extra fields the registry of the top level domain of a name requires.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name, of which only the top level domain counts.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The attributes; an empty list for a top level domain that needs none.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer<IReadOnlyList<EnomExtendedAttribute>>> GetExtendedAttributesAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct);

    /// <summary>Reads the registrar lock of a domain.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Whether the domain is locked.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer<EnomFlag>> GetRegistrarLockAsync(EnomAccount account, EnomDomainName name, CancellationToken ct);

    /// <summary>Locks or unlocks a domain.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="locked"><see langword="true"/> to lock the domain, <see langword="false"/> to unlock it.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success or the recognised refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer> SetRegistrarLockAsync(EnomAccount account, EnomDomainName name, bool locked, CancellationToken ct);

    /// <summary>Reads the automatic renewal flag of a domain.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Whether the domain renews by itself.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer<EnomFlag>> GetAutoRenewAsync(EnomAccount account, EnomDomainName name, CancellationToken ct);

    /// <summary>Sets the automatic renewal flag of a domain.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="enabled"><see langword="true"/> to renew the domain by itself.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success or the recognised refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer> SetAutoRenewAsync(EnomAccount account, EnomDomainName name, bool enabled, CancellationToken ct);

    /// <summary>Reads the account itself: the cheapest call that needs valid credentials.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>What Enom reports of the account.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer<EnomBalance>> GetBalanceAsync(EnomAccount account, CancellationToken ct);
}
