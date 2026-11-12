using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>What Enom answers to a purchase it accepted.</summary>
/// <param name="Status">Whether the registration is complete or waits for something outside the plugin.</param>
/// <param name="ExpiresAt">When the registration ends, or <see langword="null"/> when Enom does not say yet.</param>
internal sealed record EnomOrder(EnomOrderStatus Status, DateTimeOffset? ExpiresAt);
