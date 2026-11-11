namespace Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

/// <summary>
/// The state of a registration order in Enom's answer to a purchase. Values start at 1; 0 is not a status.
/// </summary>
internal enum EnomOrderStatus
{
    /// <summary>The order is complete and the domain is registered.</summary>
    Completed = 1,

    /// <summary>
    /// The order is accepted but waits for something outside the plugin, for example the registrant's consent.
    /// </summary>
    Pending = 2,
}
