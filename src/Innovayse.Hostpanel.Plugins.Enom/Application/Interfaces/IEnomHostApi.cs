using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;

/// <summary>The calls to Enom about the host records of a zone Enom hosts.</summary>
internal interface IEnomHostApi
{
    /// <summary>Reads every host record of a domain.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The records, an empty list for an empty zone.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on, including a record of a type the
    /// plugin does not know.
    /// </exception>
    Task<EnomAnswer<IReadOnlyList<EnomHostRecord>>> GetHostsAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct);

    /// <summary>Replaces every host record of a domain with a list.</summary>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="records">The complete list of records the zone should hold.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Success or the recognised refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    Task<EnomAnswer> SetHostsAsync(
        EnomAccount account,
        EnomDomainName name,
        IReadOnlyList<EnomHostRecord> records,
        CancellationToken ct);
}
