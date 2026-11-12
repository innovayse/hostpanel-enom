namespace Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

/// <summary>
/// Why a call to Enom ended without an answer the plugin can act on. Values start at 1; 0 is not a fault.
/// </summary>
internal enum EnomApiFault
{
    /// <summary>The request could not be sent or the connection failed.</summary>
    Transport = 1,

    /// <summary>The request ran out of time.</summary>
    Timeout = 2,

    /// <summary>Enom answered an HTTP status other than success.</summary>
    HttpStatus = 3,

    /// <summary>The answer is not the XML document of Enom's reseller API.</summary>
    Malformed = 4,

    /// <summary>The answer is well formed but says it did not arrive complete.</summary>
    Incomplete = 5,

    /// <summary>Enom reported a temporary fault; the same request may work later.</summary>
    Transient = 6,

    /// <summary>Enom refused in a way the plugin does not recognise, so it does not know what happened.</summary>
    Unclassified = 7,

    /// <summary>A field of the answer holds a value outside what the plugin understands.</summary>
    UnknownValue = 8,

    /// <summary>
    /// Enom refused a step that had to follow work it already did, so the plugin cannot report the work as complete.
    /// </summary>
    FollowUpRefused = 9,

    /// <summary>Enom answered that too many calls were made; the same request may work after a pause.</summary>
    RateLimited = 10,

    /// <summary>Enom answered with a server error status; the same request may work later.</summary>
    ServerError = 11,

    /// <summary>The answer did not come from the address that was called, so it is not read.</summary>
    RedirectedAway = 12,

    /// <summary>The answer is longer than the plugin reads.</summary>
    TooLarge = 13,
}
