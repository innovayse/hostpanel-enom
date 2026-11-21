using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Domain;

/// <summary>The rule that decides whether the extended attributes of an order fit what Enom lists.</summary>
public sealed class EnomExtendedAttributeRulesTests
{
    /// <summary>
    /// The attributes of a top level domain: one required with options, one required free text, one optional.
    /// </summary>
    private static readonly IReadOnlyList<EnomExtendedAttribute> Known =
    [
        new("us_nexus", true, ["C11", "C12"]),
        new("us_purpose", true, []),
        new("us_note", false, []),
    ];

    /// <summary>Builds the attributes a host sent.</summary>
    /// <param name="pairs">The names and values.</param>
    /// <returns>The attributes by name.</returns>
    private static Dictionary<string, string> Given(params (string Name, string Value)[] pairs)
    {
        return pairs.ToDictionary(pair => pair.Name, pair => pair.Value);
    }

    /// <summary>
    /// Every required attribute given with an allowed value is resolved, names and options without regard to case, and
    /// each value comes out under the name Enom lists.
    /// </summary>
    [Fact]
    public void TryResolve_RequiredAttributesWithAllowedValues_NamesThemAsEnomDoes()
    {
        var given = Given(("US_NEXUS", "c11"), ("us_purpose", "P1"), ("US_Note", "free"));

        Assert.True(EnomExtendedAttributeRules.TryResolve(Known, given, out var resolved));
        Assert.Equal(
            new Dictionary<string, string> { ["us_nexus"] = "c11", ["us_purpose"] = "P1", ["us_note"] = "free" },
            resolved);
    }

    /// <summary>A required attribute that is missing is not resolved.</summary>
    [Fact]
    public void TryResolve_MissingRequiredAttribute_IsFalse()
    {
        Assert.False(EnomExtendedAttributeRules.TryResolve(Known, Given(("us_nexus", "C11")), out _));
    }

    /// <summary>An attribute Enom does not list for the top level domain is not resolved.</summary>
    [Fact]
    public void TryResolve_UnknownAttribute_IsFalse()
    {
        var given = Given(("us_nexus", "C11"), ("us_purpose", "P1"), ("unknown", "x"));

        Assert.False(EnomExtendedAttributeRules.TryResolve(Known, given, out _));
    }

    /// <summary>A value outside the options of an attribute, and a blank value, are not resolved.</summary>
    [Fact]
    public void TryResolve_ValueOutsideTheOptionsOrBlank_IsFalse()
    {
        var badOption = Given(("us_nexus", "C99"), ("us_purpose", "P1"));
        var blank = Given(("us_nexus", "C11"), ("us_purpose", " "));

        Assert.False(EnomExtendedAttributeRules.TryResolve(Known, badOption, out _));
        Assert.False(EnomExtendedAttributeRules.TryResolve(Known, blank, out _));
    }

    /// <summary>Two names of the host that match the same attribute, whatever their case, are not resolved.</summary>
    [Fact]
    public void TryResolve_TwoNamesForTheSameAttribute_IsFalse()
    {
        var given = Given(("us_nexus", "C11"), ("US_NEXUS", "C12"), ("us_purpose", "P1"));

        Assert.False(EnomExtendedAttributeRules.TryResolve(Known, given, out _));
    }

    /// <summary>
    /// A top level domain that lists no attribute resolves an order that gives none, and refuses one that gives some.
    /// </summary>
    [Fact]
    public void TryResolve_TopLevelDomainWithoutAttributes_ResolvesOnlyNone()
    {
        Assert.True(EnomExtendedAttributeRules.TryResolve([], Given(), out var resolved));
        Assert.Empty(resolved);
        Assert.False(EnomExtendedAttributeRules.TryResolve([], Given(("us_nexus", "C11")), out _));
    }
}
