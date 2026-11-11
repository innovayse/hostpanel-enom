namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>What the account pays Enom for one top level domain, for the one year period.</summary>
/// <param name="Tld">The top level domain without a leading dot, in lower case.</param>
/// <param name="Register">The price of a registration, or <see langword="null"/> when Enom does not sell it.</param>
/// <param name="Transfer">The price of a transfer in, or <see langword="null"/> when Enom does not sell it.</param>
/// <param name="Renew">The price of a renewal, or <see langword="null"/> when Enom does not sell it.</param>
internal sealed record EnomTldPrice(string Tld, decimal? Register, decimal? Transfer, decimal? Renew);
