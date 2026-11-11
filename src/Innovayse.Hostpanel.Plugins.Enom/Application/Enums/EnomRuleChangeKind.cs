namespace Innovayse.Hostpanel.Plugins.Enom.Application.Enums;

/// <summary>
/// What a forwarding rule change decided to do with the list of rules. Values start at 1; 0 is not a decision.
/// </summary>
internal enum EnomRuleChangeKind
{
    /// <summary>Write the changed list back to Enom.</summary>
    Write = 1,

    /// <summary>The list is already as wanted; nothing is written.</summary>
    AlreadyApplied = 2,

    /// <summary>The rule to change is not in the list.</summary>
    NotFound = 3,

    /// <summary>The change would clash with an existing rule and is refused.</summary>
    Refuse = 4,
}
