namespace Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

/// <summary>The status of a transfer order as Enom numbers it; the numbers are Enom's and never change.</summary>
internal enum EnomTransferStatus
{
    /// <summary>The order was created.</summary>
    New = 0,

    /// <summary>The losing registrar's authorization was accepted.</summary>
    AuthorizationSucceeded = 1,

    /// <summary>The authorization was refused.</summary>
    AuthorizationFailed = 2,

    /// <summary>The order is being processed.</summary>
    Processing = 3,

    /// <summary>The order is queued for the registry.</summary>
    Queued = 4,

    /// <summary>The order is ready to be billed.</summary>
    ReadyForBilling = 5,

    /// <summary>The domain was transferred in.</summary>
    Complete = 6,

    /// <summary>The order was cancelled.</summary>
    Canceled = 7,
}
