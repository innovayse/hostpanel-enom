using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Domain;

/// <summary>The dates Enom writes, read as UTC.</summary>
public sealed class EnomDatesTests
{
    /// <summary>Every shape Enom writes is read.</summary>
    /// <param name="text">The date as Enom writes it.</param>
    /// <param name="expected">The moment, as an ISO text in UTC.</param>
    [Theory]
    [InlineData("6/10/2019 3:56:56 PM", "2019-06-10T15:56:56Z")]
    [InlineData("4/1/2017 7:34:00 AM", "2017-04-01T07:34:00Z")]
    [InlineData("2015-03-31 09:17:29.000", "2015-03-31T09:17:29Z")]
    [InlineData("2018-05-17 01:26:10", "2018-05-17T01:26:10Z")]
    [InlineData("12/13/2016", "2016-12-13T00:00:00Z")]
    [InlineData("Nov 26, 2014", "2014-11-26T00:00:00Z")]
    public void TryParse_KnownShape_IsReadAsUtc(string text, string expected)
    {
        var parsed = EnomDates.TryParse(text, out var value);

        Assert.True(parsed);
        Assert.Equal(DateTimeOffset.Parse(expected, System.Globalization.CultureInfo.InvariantCulture), value);
        Assert.Equal(TimeSpan.Zero, value.Offset);
    }

    /// <summary>A text in no listed shape is not guessed at.</summary>
    /// <param name="text">The text.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("tomorrow")]
    [InlineData("31/12/2019")]
    public void TryParse_UnknownShape_IsRefused(string? text)
    {
        Assert.False(EnomDates.TryParse(text, out _));
    }
}
