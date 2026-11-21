using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// The check of the extended attributes of a registration or a transfer in against what Enom lists for the top level
/// domain, written once for both orders. The plugin never sends an attribute Enom does not list, and never orders a
/// name with an attribute Enom requires left out, so an order it cannot complete correctly is refused before anything
/// is bought. Enom is asked only when the host sent attributes, so an order without any behaves as it always did.
/// </summary>
internal static class EnomExtendedAttributeChecks
{
    /// <summary>The attributes of an order that is refused, which nothing reads.</summary>
    private static readonly IReadOnlyDictionary<string, string> NoAttributes = new Dictionary<string, string>();

    /// <summary>Checks the attributes of an order and names them the way Enom lists them.</summary>
    /// <param name="domains">The calls to Enom about a domain.</param>
    /// <param name="account">The reseller account.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="given">The attributes the host sent, by name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The attributes to send by the name Enom lists, and no refusal when they fit; an empty set and the refusal of the
    /// order otherwise: a contact refusal when they do not fit, or the refusal Enom gave to the question.
    /// </returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public static async Task<(
        IReadOnlyDictionary<string, string> Attributes,
        ValueResult<RegistrarOrder, RegistrarRefusalReason>? Refusal)> ResolveAsync(
        IEnomDomainApi domains,
        EnomAccount account,
        EnomDomainName name,
        IReadOnlyDictionary<string, string> given,
        CancellationToken ct)
    {
        if (given.Count == 0)
        {
            return (given, null);
        }

        var listed = await domains.GetExtendedAttributesAsync(account, name, ct);
        if (!listed.Succeeded(out var known, out var failure))
        {
            return (NoAttributes, EnomResults.Failure<RegistrarOrder>(failure));
        }

        return EnomExtendedAttributeRules.TryResolve(known, given, out var resolved)
            ? (resolved, null)
            : (NoAttributes, ValueResult<RegistrarOrder, RegistrarRefusalReason>.Refused(
                RegistrarRefusalReason.ContactInvalid));
    }
}
