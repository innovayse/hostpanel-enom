using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Domain;

/// <summary>The domain name value: how it is read, split and refused.</summary>
public sealed class EnomDomainNameTests
{
    /// <summary>
    /// A name is split at its first dot, lower cased, and capitals, white space and a trailing dot are tolerated.
    /// </summary>
    /// <param name="text">The name as the host sends it.</param>
    /// <param name="sld">The expected second level label.</param>
    /// <param name="tld">The expected top level domain.</param>
    [Theory]
    [InlineData("example.com", "example", "com")]
    [InlineData("  Example.COM.  ", "example", "com")]
    [InlineData("shop.example.co.uk", "shop", "example.co.uk")]
    [InlineData("a-b.org", "a-b", "org")]
    public void TryParse_ValidName_SplitsAtTheFirstDot(string text, string sld, string tld)
    {
        var parsed = EnomDomainName.TryParse(text, out var name);

        Assert.True(parsed);
        Assert.NotNull(name);
        Assert.Equal(sld, name.Sld);
        Assert.Equal(tld, name.Tld);
        Assert.Equal($"{sld}.{tld}", name.Full);
    }

    /// <summary>
    /// Names Enom cannot be asked about are refused: no dot, a bad label, a punycode label, an empty or oversized name.
    /// </summary>
    /// <param name="text">The text.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("nodot")]
    [InlineData("-bad.com")]
    [InlineData("bad-.com")]
    [InlineData("under_score.com")]
    [InlineData("white space.com")]
    [InlineData("xn--bcher-kva.example")]
    [InlineData("a..com")]
    public void TryParse_InvalidName_IsRefused(string? text)
    {
        var parsed = EnomDomainName.TryParse(text, out var name);

        Assert.False(parsed);
        Assert.Null(name);
    }

    /// <summary>A label longer than 63 characters is refused, and 63 is accepted.</summary>
    [Fact]
    public void TryParse_LabelLength_IsLimitedToSixtyThree()
    {
        Assert.True(EnomDomainName.TryParse(new string('a', 63) + ".com", out _));
        Assert.False(EnomDomainName.TryParse(new string('a', 64) + ".com", out _));
    }
}
