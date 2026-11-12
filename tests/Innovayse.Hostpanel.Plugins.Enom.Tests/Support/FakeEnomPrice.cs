namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

/// <summary>What the fake Enom lists for one top level domain in its price list.</summary>
/// <param name="Tld">The top level domain, as Enom writes it.</param>
/// <param name="Register">The price the account pays for a registration.</param>
/// <param name="Renew">The price the account pays for a renewal.</param>
/// <param name="Transfer">The price the account pays for a transfer in.</param>
/// <param name="TransferEnabled">Whether Enom sells a transfer in of the top level domain.</param>
internal sealed record FakeEnomPrice(
    string Tld,
    string Register,
    string Renew,
    string Transfer,
    bool TransferEnabled = true);
