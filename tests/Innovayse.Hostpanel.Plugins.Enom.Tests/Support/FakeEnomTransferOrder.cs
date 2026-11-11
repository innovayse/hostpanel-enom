using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

/// <summary>One transfer order of the fake Enom.</summary>
internal sealed class FakeEnomTransferOrder
{
    /// <summary>Gets or sets Enom's number of the order.</summary>
    public long Id { get; set; }

    /// <summary>Gets or sets the domain the order transfers.</summary>
    public string Domain { get; set; } = string.Empty;

    /// <summary>Gets or sets where the order stands.</summary>
    public EnomTransferStatus Status { get; set; }
}
