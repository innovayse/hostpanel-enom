using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Domain;

/// <summary>When two host records are the same record.</summary>
public sealed class EnomHostRecordTests
{
    /// <summary>The same type, host and value match, whatever the capitals and a trailing dot on a name.</summary>
    [Fact]
    public void Matches_SameRecord_IgnoresCaseAndTrailingDot()
    {
        var one = new EnomHostRecord(EnomHostType.Cname, "WWW", "Target.Example.Com.", null);
        var other = new EnomHostRecord(EnomHostType.Cname, "www", "target.example.com", null);

        Assert.True(one.Matches(other));
    }

    /// <summary>A different type, host, value or mail preference is another record.</summary>
    [Fact]
    public void Matches_DifferentRecord_DoesNotMatch()
    {
        var mail = new EnomHostRecord(EnomHostType.Mx, "@", "mail.example.com.", 10);

        Assert.False(mail.Matches(mail with { Type = EnomHostType.Cname }));
        Assert.False(mail.Matches(mail with { Name = "mail" }));
        Assert.False(mail.Matches(mail with { Address = "other.example.com." }));
        Assert.False(mail.Matches(mail with { Preference = 20 }));
    }

    /// <summary>A mail record without a preference is read with Enom's default of ten.</summary>
    [Fact]
    public void Matches_MissingMailPreference_IsTheDefault()
    {
        var withDefault = new EnomHostRecord(
            EnomHostType.Mx,
            "@",
            "mail.example.com.",
            EnomHostRecord.DefaultMxPreference);
        var without = withDefault with { Preference = null };

        Assert.True(withDefault.Matches(without));
    }
}
