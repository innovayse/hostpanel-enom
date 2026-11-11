using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>What Enom reports of the registration of a name in the account.</summary>
/// <param name="Status">How far the registration has come.</param>
internal sealed record EnomRegistrationState(EnomRegistrationStatus Status);
