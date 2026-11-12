namespace Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

/// <summary>What a check of a domain name found. Values start at 1; 0 is not a status.</summary>
internal enum EnomNameStatus
{
    /// <summary>The name is not registered and Enom would register it at the ordinary price.</summary>
    Available = 1,

    /// <summary>The name is registered.</summary>
    Registered = 2,

    /// <summary>
    /// The name is free but not for sale at the ordinary price: a premium name or one in an early access period.
    /// </summary>
    NotOffered = 3,
}
