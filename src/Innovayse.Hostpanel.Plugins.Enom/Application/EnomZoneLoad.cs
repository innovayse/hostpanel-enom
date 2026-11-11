using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// The outcome of loading the host records of a zone for a change: the records, or the reason an operation cannot go
/// on.
/// A zone Enom does not host, because the domain uses other nameservers, is not an error: it is an operation Enom
/// cannot
/// do, which the host is told as not supported.
/// </summary>
internal sealed class EnomZoneLoad
{
    /// <summary>The records, or <see langword="null"/> when the zone could not be loaded.</summary>
    private readonly IReadOnlyList<EnomHostRecord>? _records;

    /// <summary>The refusal, or <see langword="null"/> when the zone was loaded or is not hosted by Enom.</summary>
    private readonly EnomFailureKind? _failure;

    /// <summary>Initializes the outcome.</summary>
    /// <param name="records">The records, or <see langword="null"/>.</param>
    /// <param name="failure">The refusal, or <see langword="null"/>.</param>
    private EnomZoneLoad(IReadOnlyList<EnomHostRecord>? records, EnomFailureKind? failure)
    {
        _records = records;
        _failure = failure;
    }

    /// <summary>Gets the records when the zone was loaded; <see langword="null"/> otherwise.</summary>
    public IReadOnlyList<EnomHostRecord>? Records => _records;

    /// <summary>Builds the outcome of a zone that was loaded.</summary>
    /// <param name="records">Every record of the zone.</param>
    /// <returns>The outcome.</returns>
    public static EnomZoneLoad Loaded(IReadOnlyList<EnomHostRecord> records)
    {
        return new EnomZoneLoad(records, null);
    }

    /// <summary>Builds the outcome of a domain whose zone Enom does not host.</summary>
    /// <returns>The outcome.</returns>
    public static EnomZoneLoad NotHosted()
    {
        return new EnomZoneLoad(null, null);
    }

    /// <summary>Builds the outcome of a refusal.</summary>
    /// <param name="failure">The recognised refusal.</param>
    /// <returns>The outcome.</returns>
    public static EnomZoneLoad Failed(EnomFailureKind failure)
    {
        return new EnomZoneLoad(null, failure);
    }

    /// <summary>Turns an outcome without records into the result of an action.</summary>
    /// <returns>Not supported for a zone Enom does not host, otherwise the refusal.</returns>
    public OperationResult<RegistrarRefusalReason> ToAction()
    {
        return _failure is { } failure
            ? EnomResults.Failure(failure, RegistrarRefusalReason.DnsRecordInvalid)
            : OperationResult<RegistrarRefusalReason>.NotSupported();
    }

    /// <summary>Turns an outcome without records into the result of a read.</summary>
    /// <typeparam name="T">The value the read answers.</typeparam>
    /// <returns>Not supported for a zone Enom does not host, otherwise the refusal.</returns>
    public ValueResult<T, RegistrarRefusalReason> ToValue<T>()
        where T : class
    {
        return _failure is { } failure
            ? EnomResults.Failure<T>(failure, RegistrarRefusalReason.DnsRecordInvalid)
            : ValueResult<T, RegistrarRefusalReason>.NotSupported();
    }
}
