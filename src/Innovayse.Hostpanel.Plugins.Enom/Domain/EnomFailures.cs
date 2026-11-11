using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// Decides what an Enom error answer means. It reads only numbers: Enom's six digit response numbers by their parts and
/// the registry return code. It never reads the error text, because the text echoes what the caller sent and so can be
/// made to say anything. An answer that none of these rules recognises is not a refusal the plugin may report; the
/// caller
/// throws for it.
/// </summary>
internal static class EnomFailures
{
    /// <summary>Classifies one response number as a final refusal.</summary>
    /// <param name="number">The response number.</param>
    /// <returns>
    /// The refusal, or <see langword="null"/> when the number is not one the plugin recognises as final.
    /// </returns>
    public static EnomFailureKind? Classify(EnomResponseNumber number)
    {
        var parameter = number.Parameter;
        var error = number.Error;
        if (parameter == EnomResponseParameter.DomainNotUnderAccount)
        {
            return EnomFailureKind.DomainNotHeld;
        }

        if (parameter is EnomResponseParameter.AccessStoredProcedure
            or EnomResponseParameter.AccessControlLock
            or EnomResponseParameter.AccessEscrowHold
            or EnomResponseParameter.AccessInvalidPartyId
            or EnomResponseParameter.AccessInvalidAccessType)
        {
            return EnomFailureKind.AccessDenied;
        }

        if (number.Origin == EnomResponseSystem.Authentication)
        {
            return EnomFailureKind.NotAuthenticated;
        }

        return error switch
        {
            EnomResponseError.Unauthorized => EnomFailureKind.AccessDenied,
            EnomResponseError.InsufficientBalance => EnomFailureKind.InsufficientFunds,
            _ => ClassifyByParameter(number),
        };
    }

    /// <summary>Classifies a registry return code as a final refusal.</summary>
    /// <param name="rrpCode">The registry return code of the answer.</param>
    /// <returns>
    /// The refusal, or <see langword="null"/> when the code is not one the plugin recognises as final.
    /// </returns>
    public static EnomFailureKind? Classify(int rrpCode)
    {
        return rrpCode switch
        {
            EnomRrpCodes.AuthenticationFailed => EnomFailureKind.NotAuthenticated,
            EnomRrpCodes.AuthorizationFailed => EnomFailureKind.AccessDenied,
            EnomRrpCodes.CreditLimitExceeded => EnomFailureKind.InsufficientFunds,
            EnomRrpCodes.NotUnique or EnomRrpCodes.AlreadyRegistered => EnomFailureKind.DomainTaken,
            EnomRrpCodes.AlreadyFlaggedForTransfer
                or EnomRrpCodes.EntityOnHold
                or EnomRrpCodes.NotUpForRenewal
                or EnomRrpCodes.ParentStatusForbids
                or EnomRrpCodes.DomainStatusForbids
                or EnomRrpCodes.DomainPendingTransfer
                or EnomRrpCodes.AlreadyRenewed => EnomFailureKind.PolicyViolation,
            _ => null,
        };
    }

    /// <summary>
    /// Tells whether a response number reports a temporary fault, so that the same request may work later.
    /// </summary>
    /// <param name="number">The response number.</param>
    /// <returns><see langword="true"/> for a fault of Enom or of the way to it.</returns>
    public static bool IsTransient(EnomResponseNumber number)
    {
        return number.Origin is EnomResponseSystem.System or EnomResponseSystem.Unknown
            || number.Error is EnomResponseError.ConnectionFailed
                or EnomResponseError.FailedToRetrieve
                or EnomResponseError.Maintenance
                or EnomResponseError.FailedToSend
                or EnomResponseError.FailedToProcess;
    }

    /// <summary>Tells whether a registry return code reports a temporary fault.</summary>
    /// <param name="rrpCode">The registry return code of the answer.</param>
    /// <returns><see langword="true"/> for a fault of Enom or of the registry connection.</returns>
    public static bool IsTransient(int rrpCode)
    {
        return rrpCode is EnomRrpCodes.ServerErrorClosing
            or EnomRrpCodes.ServerErrorRetry
            or EnomRrpCodes.SessionTimeout
            or EnomRrpCodes.TooManySessions
            or EnomRrpCodes.CommandFailed
            or EnomRrpCodes.ProxyUnavailable;
    }

    /// <summary>
    /// Classifies a number by the parameter it is about, once the rules that hold for every parameter did not apply.
    /// </summary>
    /// <param name="number">The response number.</param>
    /// <returns>The refusal, or <see langword="null"/>.</returns>
    private static EnomFailureKind? ClassifyByParameter(EnomResponseNumber number)
    {
        var parameter = number.Parameter;
        var error = number.Error;
        if (parameter == EnomResponseParameter.Tld
            && error is EnomResponseError.Invalid or EnomResponseError.NotAvailable or EnomResponseError.NotFound)
        {
            return EnomFailureKind.TldNotSupported;
        }

        if (parameter is EnomResponseParameter.Sld
            or EnomResponseParameter.Tld
            or EnomResponseParameter.DomainName
            or EnomResponseParameter.DomainNameId)
        {
            return error switch
            {
                EnomResponseError.NotFound => EnomFailureKind.DomainNotHeld,
                EnomResponseError.Duplicate => EnomFailureKind.DomainTaken,
                _ => ClassifyPolicy(number),
            };
        }

        if (parameter is EnomResponseParameter.NameServerName
                or EnomResponseParameter.NameServerAddress
                or EnomResponseParameter.NameServers
            && (IsMalformedValue(error) || error is EnomResponseError.NotAvailable or EnomResponseError.NotFound))
        {
            return EnomFailureKind.NameserverRejected;
        }

        if ((number.IsContactField()
                || parameter is EnomResponseParameter.RegistrantContact
                    or EnomResponseParameter.ContactGeneric
                    or EnomResponseParameter.ContactInformation)
            && IsMalformedValue(error))
        {
            return EnomFailureKind.ContactRejected;
        }

        if (parameter is EnomResponseParameter.HostRecords
                or EnomResponseParameter.HostName
                or EnomResponseParameter.HostAddress
                or EnomResponseParameter.MxPreference
                or EnomResponseParameter.RecordType
            && IsMalformedValue(error))
        {
            return EnomFailureKind.DnsRecordRejected;
        }

        if (parameter is EnomResponseParameter.AuthorizationAnswer or EnomResponseParameter.Authorization
            && error is EnomResponseError.Invalid
                or EnomResponseError.Declined
                or EnomResponseError.NotFound
                or EnomResponseError.Missing)
        {
            return EnomFailureKind.EppRejected;
        }

        return ClassifyPolicy(number);
    }

    /// <summary>Classifies a policy refusal.</summary>
    /// <param name="number">The response number.</param>
    /// <returns>
    /// <see cref="EnomFailureKind.PolicyViolation"/> for a policy error, otherwise <see langword="null"/>.
    /// </returns>
    private static EnomFailureKind? ClassifyPolicy(EnomResponseNumber number)
    {
        return number.Error == EnomResponseError.PolicyViolation || number.Origin == EnomResponseSystem.Policy
            ? EnomFailureKind.PolicyViolation
            : null;
    }

    /// <summary>Tells whether an error bit says a value was missing or malformed.</summary>
    /// <param name="error">The error bit.</param>
    /// <returns><see langword="true"/> for a missing, out of range, invalid or mistyped value.</returns>
    private static bool IsMalformedValue(EnomResponseError error)
    {
        return error is EnomResponseError.Missing
            or EnomResponseError.OutOfRange
            or EnomResponseError.Invalid
            or EnomResponseError.TypeMismatch;
    }
}
