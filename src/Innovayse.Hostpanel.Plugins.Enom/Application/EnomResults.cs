using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Enom.Application.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// Builds the host's results out of Enom's recognised refusals, in one place. A domain the account does not hold is a
/// not
/// found answer; every other refusal is a refusal with a reason in the host's terms, never Enom's text.
/// </summary>
internal static class EnomResults
{
    /// <summary>Builds the result of an action Enom refused.</summary>
    /// <param name="kind">The recognised refusal.</param>
    /// <param name="policy">What a policy refusal means for this operation.</param>
    /// <returns>Not found for a domain the account does not hold, otherwise a refusal.</returns>
    public static OperationResult<RegistrarRefusalReason> Failure(
        EnomFailureKind kind,
        RegistrarRefusalReason policy = RegistrarRefusalReason.Other)
    {
        return kind == EnomFailureKind.DomainNotHeld
            ? OperationResult<RegistrarRefusalReason>.NotFound()
            : OperationResult<RegistrarRefusalReason>.Refused(ReasonOf(kind, policy));
    }

    /// <summary>Builds the result of a read or an order Enom refused.</summary>
    /// <typeparam name="T">The value the operation answers.</typeparam>
    /// <param name="kind">The recognised refusal.</param>
    /// <param name="policy">What a policy refusal means for this operation.</param>
    /// <returns>Not found for a domain the account does not hold, otherwise a refusal.</returns>
    public static ValueResult<T, RegistrarRefusalReason> Failure<T>(
        EnomFailureKind kind,
        RegistrarRefusalReason policy = RegistrarRefusalReason.Other)
        where T : class
    {
        return kind == EnomFailureKind.DomainNotHeld
            ? ValueResult<T, RegistrarRefusalReason>.NotFound()
            : ValueResult<T, RegistrarRefusalReason>.Refused(ReasonOf(kind, policy));
    }

    /// <summary>Builds the result of an action that could not even be addressed.</summary>
    /// <param name="fault">Why there is no target.</param>
    /// <returns>A refusal for a missing configuration, not found for a name the account cannot hold.</returns>
    public static OperationResult<RegistrarRefusalReason> Fault(EnomTargetFault fault)
    {
        return fault == EnomTargetFault.NotConfigured
            ? OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.AccessDenied)
            : OperationResult<RegistrarRefusalReason>.NotFound();
    }

    /// <summary>Builds the result of a read or an order that could not even be addressed.</summary>
    /// <typeparam name="T">The value the operation answers.</typeparam>
    /// <param name="fault">Why there is no target.</param>
    /// <returns>A refusal for a missing configuration, not found for a name the account cannot hold.</returns>
    public static ValueResult<T, RegistrarRefusalReason> Fault<T>(EnomTargetFault fault)
        where T : class
    {
        return fault == EnomTargetFault.NotConfigured
            ? ValueResult<T, RegistrarRefusalReason>.Refused(RegistrarRefusalReason.AccessDenied)
            : ValueResult<T, RegistrarRefusalReason>.NotFound();
    }

    /// <summary>Translates a refusal into the host's reason.</summary>
    /// <param name="kind">The recognised refusal.</param>
    /// <param name="policy">What a policy refusal means for this operation.</param>
    /// <returns>The reason.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is not a defined refusal.</exception>
    private static RegistrarRefusalReason ReasonOf(EnomFailureKind kind, RegistrarRefusalReason policy)
    {
        return kind switch
        {
            EnomFailureKind.NotAuthenticated or EnomFailureKind.AccessDenied => RegistrarRefusalReason.AccessDenied,
            EnomFailureKind.InsufficientFunds => RegistrarRefusalReason.InsufficientFunds,
            EnomFailureKind.DomainNotHeld => RegistrarRefusalReason.Other,
            EnomFailureKind.TldNotSupported => RegistrarRefusalReason.TldNotSupported,
            EnomFailureKind.DomainTaken => RegistrarRefusalReason.DomainUnavailable,
            EnomFailureKind.NameserverRejected => RegistrarRefusalReason.NameserverInvalid,
            EnomFailureKind.ContactRejected => RegistrarRefusalReason.ContactInvalid,
            EnomFailureKind.DnsRecordRejected => RegistrarRefusalReason.DnsRecordInvalid,
            EnomFailureKind.EppRejected => RegistrarRefusalReason.EppCodeInvalid,
            EnomFailureKind.PolicyViolation => policy,
            EnomFailureKind.ServiceNotOffered => RegistrarRefusalReason.Other,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Not a refusal the plugin knows."),
        };
    }
}
