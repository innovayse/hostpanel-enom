namespace Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

/// <summary>
/// The nature of an Enom error, the second and third digits of a response number. The numbers are Enom's, from its
/// published list of API error codes; only the natures the plugin reacts to are listed.
/// </summary>
internal enum EnomResponseError
{
    /// <summary>A parameter is missing.</summary>
    Missing = 1,

    /// <summary>A value is a duplicate.</summary>
    Duplicate = 2,

    /// <summary>A value is out of range.</summary>
    OutOfRange = 3,

    /// <summary>A value is invalid.</summary>
    Invalid = 4,

    /// <summary>A value has the wrong type.</summary>
    TypeMismatch = 5,

    /// <summary>A policy was violated.</summary>
    PolicyViolation = 6,

    /// <summary>A connection failed.</summary>
    ConnectionFailed = 7,

    /// <summary>Something could not be retrieved.</summary>
    FailedToRetrieve = 8,

    /// <summary>The caller is not authorized.</summary>
    Unauthorized = 13,

    /// <summary>A payment was declined.</summary>
    Declined = 14,

    /// <summary>Something is not available.</summary>
    NotAvailable = 15,

    /// <summary>Something was not found.</summary>
    NotFound = 16,

    /// <summary>A system is down for maintenance.</summary>
    Maintenance = 18,

    /// <summary>Something could not be sent.</summary>
    FailedToSend = 20,

    /// <summary>Something could not be processed.</summary>
    FailedToProcess = 21,

    /// <summary>The reseller balance is too low.</summary>
    InsufficientBalance = 24,
}
