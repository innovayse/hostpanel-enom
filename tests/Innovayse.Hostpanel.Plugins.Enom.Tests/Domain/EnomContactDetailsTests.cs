using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Domain;

/// <summary>The contact value: comparison and what it prints.</summary>
public class EnomContactDetailsTests
{
    /// <summary>A contact with recognisable personal data.</summary>
    private static readonly EnomContactDetails Contact = new(
        "Ada",
        "Lovelace",
        "Analytical Engines",
        "ada@example.test",
        "+1.5550100",
        "1 Example Street",
        "Floor 2",
        "Example City",
        "Example State",
        "00000",
        "US");

    /// <summary>Spelling differences that carry no meaning do not make a different contact.</summary>
    [Fact]
    public void SameAs_CapitalsWhiteSpaceAndPhoneSpelling_AreTheSameContact()
    {
        var other = Contact with { FirstName = " ADA ", Phone = "+1 555-0100", Organization = "analytical engines" };

        Assert.True(Contact.SameAs(other));
    }

    /// <summary>No organization and an empty one are the same, and a changed detail is a different contact.</summary>
    [Fact]
    public void SameAs_ChangedDetail_IsDifferent()
    {
        Assert.True((Contact with { Address2 = null }).SameAs(Contact with { Address2 = " " }));
        Assert.False(Contact.SameAs(Contact with { City = "Elsewhere" }));
        Assert.False(Contact.SameAs(Contact with { Phone = "+1.5550101" }));
    }

    /// <summary>The printed form hides every personal detail, so a log line or an exception cannot leak it.</summary>
    [Fact]
    public void ToString_HidesPersonalData()
    {
        var printed = Contact.ToString();

        string[] secrets =
        [
            "Ada", "Lovelace", "Analytical", "ada@example.test", "5550100", "Example Street", "Floor", "Example City",
            "Example State",
        ];
        foreach (var secret in secrets)
        {
            Assert.DoesNotContain(secret, printed, StringComparison.Ordinal);
        }
    }
}
