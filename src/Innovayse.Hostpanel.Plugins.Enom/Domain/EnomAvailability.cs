using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>What a check of a domain name found, with the limits Enom reports for its top level domain.</summary>
/// <param name="Status">Whether the name is free, taken or not for sale at the ordinary price.</param>
/// <param name="AllowsWhoisPrivacy">
/// <see langword="true"/> when Enom sells its privacy service for the top level domain.
/// </param>
/// <param name="MinYears">The fewest years a registration may run.</param>
/// <param name="MaxYears">The most years a registration may run.</param>
internal sealed record EnomAvailability(EnomNameStatus Status, bool AllowsWhoisPrivacy, int MinYears, int MaxYears);
