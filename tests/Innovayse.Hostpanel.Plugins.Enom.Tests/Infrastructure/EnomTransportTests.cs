using System.Net;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Enom.Application;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Tests.Support;
using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Infrastructure;

/// <summary>
/// How the plugin talks to Enom: which address it uses, where the credentials go, how answers are read, and what a
/// failure reveals. Every test runs the real plugin against the fake Enom behind the HTTP boundary.
/// </summary>
public sealed class EnomTransportTests
{
    /// <summary>
    /// The credentials travel only in the body of a POST request, never in the address, and a test mode connection
    /// reaches only Enom's test host.
    /// </summary>
    [Fact]
    public async Task Request_InTestMode_GoesToTheTestHostWithCredentialsInTheBody()
    {
        var harness = new EnomHarness();

        await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(harness.Connection, "example.com"),
            CancellationToken.None);

        var request = Assert.Single(harness.Server.Requests);
        Assert.Equal("resellertest.enom.com", request.Host);
        Assert.Equal("/interface.asp", request.Path);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(string.Empty, request.Address.Query);
        AssertNoSecrets(request.Address.ToString());
        Assert.Equal(FakeEnomServer.Uid, request.Query["uid"]);
        Assert.Equal(FakeEnomServer.Token, request.Query["pw"]);
        Assert.Equal("xml", request.Query["responsetype"]);
        Assert.Equal("Check", request.Command);
        Assert.Equal("example", request.Query["SLD"]);
        Assert.Equal("com", request.Query["TLD"]);
    }

    /// <summary>
    /// A live connection reaches Enom's production host, and an address saved by the admin is never used.
    /// </summary>
    [Fact]
    public async Task Request_Live_GoesToTheProductionHostWhateverAddressWasSaved()
    {
        var harness = new EnomHarness();
        var live = new RegistrarConnection(
            FakeEnomServer.Uid,
            FakeEnomServer.Token,
            "https://elsewhere.example.test/steal",
            null,
            false);

        await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(live, "example.com"),
            CancellationToken.None);

        Assert.Equal("reseller.enom.com", Assert.Single(harness.Server.Requests).Host);
    }

    /// <summary>
    /// A non-success HTTP status throws, naming the command and the status and nothing of the request.
    /// </summary>
    [Fact]
    public async Task Response_HttpError_ThrowsWithoutTheRequest()
    {
        var harness = new EnomHarness();
        harness.Server.Intercept = _ => new FakeReply(
            HttpStatusCode.BadGateway,
            "<html>proxy text with " + FakeEnomServer.Token + "</html>");

        var exception = await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.CheckAvailabilityAsync(
                new RegistrarAvailabilityContext(harness.Connection, "example.com"),
                CancellationToken.None));

        Assert.Equal(EnomApiFault.HttpStatus, exception.Fault);
        Assert.Equal(502, exception.HttpStatus);
        AssertNoSecrets(exception.Message);
    }

    /// <summary>An answer that is not Enom's XML, or that did not arrive whole, throws.</summary>
    /// <param name="body">The body Enom answers.</param>
    /// <param name="fault">
    /// The fault the plugin reports, as the number of its enum value: the enum is internal and a test method cannot
    /// expose it.
    /// </param>
    [Theory]
    [InlineData("not xml at all", (int)EnomApiFault.Malformed)]
    [InlineData("<other><ErrCount>0</ErrCount><Done>true</Done></other>", (int)EnomApiFault.Malformed)]
    [InlineData("<interface-response><Done>true</Done></interface-response>", (int)EnomApiFault.Malformed)]
    [InlineData("<interface-response><ErrCount>0</ErrCount></interface-response>", (int)EnomApiFault.Incomplete)]
    [InlineData(
        "<interface-response><ErrCount>0</ErrCount><Done>false</Done></interface-response>",
        (int)EnomApiFault.Incomplete)]
    public async Task Response_NotAWholeEnomAnswer_Throws(string body, int fault)
    {
        var harness = new EnomHarness();
        harness.Server.Intercept = _ => new FakeReply(HttpStatusCode.OK, body);

        var exception = await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.CheckAvailabilityAsync(
                new RegistrarAvailabilityContext(harness.Connection, "example.com"),
                CancellationToken.None));

        Assert.Equal((EnomApiFault)fault, exception.Fault);
    }

    /// <summary>
    /// A document that declares a DTD is refused before anything in it is read, so no entity can be expanded or
    /// fetched.
    /// </summary>
    [Fact]
    public async Task Response_WithADocumentType_IsRefused()
    {
        var harness = new EnomHarness();
        harness.Server.Intercept = _ => new FakeReply(
            HttpStatusCode.OK,
            "<?xml version=\"1.0\"?><!DOCTYPE interface-response [<!ENTITY secret SYSTEM \"file:///etc/passwd\">]>"
            + "<interface-response><ErrCount>0</ErrCount><Done>true</Done><x>&secret;</x></interface-response>");

        var exception = await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.CheckAvailabilityAsync(
                new RegistrarAvailabilityContext(harness.Connection, "example.com"),
                CancellationToken.None));

        Assert.Equal(EnomApiFault.Malformed, exception.Fault);
    }

    /// <summary>
    /// A refusal the plugin does not recognise throws, with the numbers and never the text Enom sent.
    /// </summary>
    [Fact]
    public async Task Refusal_Unrecognised_ThrowsWithNumbersOnly()
    {
        var harness = new EnomHarness();
        harness.Server.Intercept = _ => new FakeReply(HttpStatusCode.OK, FakeEnomServer.Fail(299999));

        var exception = await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.CheckAvailabilityAsync(
                new RegistrarAvailabilityContext(harness.Connection, "example.com"),
                CancellationToken.None));

        Assert.Equal(EnomApiFault.Unclassified, exception.Fault);
        Assert.Equal(new[] { 299999 }, exception.ResponseNumbers.ToArray());
        Assert.DoesNotContain("the-caller-text", exception.Message, StringComparison.Ordinal);
        AssertNoSecrets(exception.Message);
        Assert.All(
            harness.Logger.Messages,
            line => Assert.DoesNotContain("the-caller-text", line, StringComparison.Ordinal));
    }

    /// <summary>A temporary fault of Enom throws as transient, so the host retries.</summary>
    [Fact]
    public async Task Refusal_SystemFault_ThrowsAsTransient()
    {
        var harness = new EnomHarness();
        harness.Server.Intercept = _ => new FakeReply(
            HttpStatusCode.OK,
            FakeEnomServer.Fail(FakeEnomServer.SystemFault));

        var exception = await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.CheckAvailabilityAsync(
                new RegistrarAvailabilityContext(harness.Connection, "example.com"),
                CancellationToken.None));

        Assert.Equal(EnomApiFault.Transient, exception.Fault);
    }

    /// <summary>
    /// Whatever the pipeline throws, a refused connection, an I/O fault or an exception of a kind the plugin does not
    /// know, the plugin throws one exception that carries neither the request address nor the inner message.
    /// </summary>
    /// <param name="kind">Which exception the pipeline throws: 0 for a connection, 1 for I/O, 2 for any other.</param>
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task Connection_AnyFailure_ThrowsWithoutTheAddress(int kind)
    {
        var message = "Failure for https://reseller.enom.com/interface.asp?uid="
            + FakeEnomServer.Uid
            + "&pw="
            + FakeEnomServer.Token;
        Exception failure = kind switch
        {
            0 => new HttpRequestException(message),
            1 => new IOException(message),
            _ => new InvalidOperationException(message),
        };
        var plugin = new EnomRegistrar(
            new FakePanelTransport(new ThrowingHandler(failure)),
            new ConfigurationBuilder().Build(),
            new RecordingLogger());
        var connection = new RegistrarConnection(FakeEnomServer.Uid, FakeEnomServer.Token, null, null, false);

        var exception = await Assert.ThrowsAsync<EnomApiException>(
            () => plugin.CheckAvailabilityAsync(
                new RegistrarAvailabilityContext(connection, "example.com"),
                CancellationToken.None));

        Assert.Equal(EnomApiFault.Transport, exception.Fault);
        Assert.Null(exception.InnerException);
        AssertNoSecrets(exception.Message);
    }

    /// <summary>Cancelling the call cancels the request and is not reported as a failure of Enom.</summary>
    [Fact]
    public async Task Cancellation_IsHonoured()
    {
        var harness = new EnomHarness();
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => harness.Plugin.CheckAvailabilityAsync(
                new RegistrarAvailabilityContext(harness.Connection, "example.com"),
                source.Token));
    }

    /// <summary>No log line of any call holds the credentials or the request address.</summary>
    [Fact]
    public async Task Logs_NeverHoldCredentialsOrAddresses()
    {
        var harness = new EnomHarness();
        harness.Server.Intercept = _ => new FakeReply(HttpStatusCode.OK, FakeEnomServer.Fail(FakeEnomServer.BadLogin));

        await harness.Plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(harness.Connection, "example.com"),
            CancellationToken.None);

        Assert.NotEmpty(harness.Logger.Messages);
        Assert.All(harness.Logger.Messages, AssertNoSecrets);
        Assert.All(
            harness.Logger.Messages,
            line => Assert.DoesNotContain("enom.com", line, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The account prints without its id and token.</summary>
    [Fact]
    public void Account_ToString_HidesTheCredentials()
    {
        var account = new EnomAccount(FakeEnomServer.Uid, FakeEnomServer.Token, EnomEnvironment.Test);

        AssertNoSecrets(account.ToString());
    }

    /// <summary>
    /// Asserts that a text holds neither the account id, the token nor an address with a query string.
    /// </summary>
    /// <param name="text">The text a log line or an exception would show.</param>
    private static void AssertNoSecrets(string text)
    {
        Assert.DoesNotContain(FakeEnomServer.Token, text, StringComparison.Ordinal);
        Assert.DoesNotContain(FakeEnomServer.Uid, text, StringComparison.Ordinal);
        Assert.DoesNotContain("interface.asp", text, StringComparison.Ordinal);
        Assert.DoesNotContain("pw=", text, StringComparison.Ordinal);
    }
}
