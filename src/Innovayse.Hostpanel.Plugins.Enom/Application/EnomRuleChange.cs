using Innovayse.Hostpanel.Plugins.Enom.Application.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// What a change of the forwarding rules decided: what to do, and the list to write when it is a write.
/// </summary>
/// <param name="Kind">What to do.</param>
/// <param name="Rules">The list of rules to write; the unchanged list for every decision but a write.</param>
internal sealed record EnomRuleChange(EnomRuleChangeKind Kind, IReadOnlyList<EnomForwardingRule> Rules);
