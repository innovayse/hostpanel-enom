namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>What Enom answers to a renewal it carried out.</summary>
/// <param name="ExpiresAt">The new expiry, or <see langword="null"/> when Enom does not say.</param>
internal sealed record EnomExtension(DateTimeOffset? ExpiresAt);
