using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Domain;

/// <summary>What Enom's error numbers mean: only the numbers are read, never the text.</summary>
public sealed class EnomFailuresTests
{
    /// <summary>A response number is split into the system, the nature of the error and the parameter.</summary>
    [Fact]
    public void ResponseNumber_IsReadByItsParts()
    {
        var number = new EnomResponseNumber(524181);

        Assert.Equal(EnomResponseSystem.Authentication, number.Origin);
        Assert.Equal(EnomResponseError.InsufficientBalance, number.Error);
        Assert.Equal(181, number.ParameterNumber);
    }

    /// <summary>Only six digit numbers are response numbers.</summary>
    /// <param name="text">The text.</param>
    /// <param name="expected">Whether it reads.</param>
    [Theory]
    [InlineData("316153", true)]
    [InlineData("99999", false)]
    [InlineData("1000000", false)]
    [InlineData("abc", false)]
    [InlineData("-316153", false)]
    [InlineData("", false)]
    public void ResponseNumber_TryParse_AcceptsOnlySixDigits(string text, bool expected)
    {
        Assert.Equal(expected, EnomResponseNumber.TryParse(text, out _));
    }

    /// <summary>The numbers the plugin recognises map to their final refusals.</summary>
    /// <param name="number">The response number.</param>
    /// <param name="expected">
    /// The refusal, as the number of its enum value: the enum is internal and a test method cannot expose it.
    /// </param>
    [Theory]
    [InlineData(316153, (int)EnomFailureKind.DomainNotHeld)]
    [InlineData(416380, (int)EnomFailureKind.DomainNotHeld)]
    [InlineData(413155, (int)EnomFailureKind.NotAuthenticated)]
    [InlineData(313000, (int)EnomFailureKind.AccessDenied)]
    [InlineData(524181, (int)EnomFailureKind.InsufficientFunds)]
    [InlineData(302153, (int)EnomFailureKind.DomainTaken)]
    [InlineData(316152, (int)EnomFailureKind.TldNotSupported)]
    [InlineData(304158, (int)EnomFailureKind.NameserverRejected)]
    [InlineData(304019, (int)EnomFailureKind.ContactRejected)]
    [InlineData(304171, (int)EnomFailureKind.DnsRecordRejected)]
    [InlineData(304185, (int)EnomFailureKind.EppRejected)]
    [InlineData(706000, (int)EnomFailureKind.PolicyViolation)]
    [InlineData(306153, (int)EnomFailureKind.PolicyViolation)]
    public void Classify_RecognisedNumber_IsAFinalRefusal(int number, int expected)
    {
        Assert.Equal((EnomFailureKind)expected, EnomFailures.Classify(new EnomResponseNumber(number)));
    }

    /// <summary>A number the plugin does not recognise is not a refusal it may report.</summary>
    /// <param name="number">The response number.</param>
    [Theory]
    [InlineData(299999)]
    [InlineData(304999)]
    [InlineData(600000)]
    public void Classify_UnknownNumber_IsNotAFinalRefusal(int number)
    {
        Assert.Null(EnomFailures.Classify(new EnomResponseNumber(number)));
    }

    /// <summary>Faults of Enom or of the way to it are temporary.</summary>
    /// <param name="number">The response number.</param>
    /// <param name="expected">Whether the fault is temporary.</param>
    [Theory]
    [InlineData(600000, true)]
    [InlineData(307000, true)]
    [InlineData(318000, true)]
    [InlineData(316153, false)]
    public void IsTransient_ResponseNumber_ReadsTheSystemAndTheError(int number, bool expected)
    {
        Assert.Equal(expected, EnomFailures.IsTransient(new EnomResponseNumber(number)));
    }

    /// <summary>The registry return codes classify the same way.</summary>
    [Fact]
    public void Classify_RegistryCode_IsRecognisedOrNot()
    {
        Assert.Equal(EnomFailureKind.InsufficientFunds, EnomFailures.Classify(EnomRrpCodes.CreditLimitExceeded));
        Assert.Equal(EnomFailureKind.NotAuthenticated, EnomFailures.Classify(EnomRrpCodes.AuthenticationFailed));
        Assert.Equal(EnomFailureKind.PolicyViolation, EnomFailures.Classify(EnomRrpCodes.AlreadyRenewed));
        Assert.Null(EnomFailures.Classify(999));
        Assert.True(EnomFailures.IsTransient(EnomRrpCodes.ServerErrorRetry));
        Assert.False(EnomFailures.IsTransient(EnomRrpCodes.AuthenticationFailed));
    }
}
