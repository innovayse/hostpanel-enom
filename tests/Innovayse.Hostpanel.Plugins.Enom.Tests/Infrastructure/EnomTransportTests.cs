using System.Net;
using Hostpanel.Sdk.Plugins.Http;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Enom.Application;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Infrastructure;
using Innovayse.Hostpanel.Plugins.Enom.Tests.Support;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;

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
        Assert.Equal("https://resellertest.enom.com/interface.asp", request.Address.ToString());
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
    /// A non-success HTTP status throws, naming the command and the status and nothing of the request; a status that
    /// says too many calls and a server error are faults of their own, so the host can tell a pause from a failure.
    /// </summary>
    /// <param name="status">The HTTP status Enom answers.</param>
    /// <param name="fault">
    /// The fault the plugin reports, as the number of its enum value: the enum is internal and a test method cannot
    /// expose it.
    /// </param>
    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, (int)EnomApiFault.RateLimited)]
    [InlineData(HttpStatusCode.InternalServerError, (int)EnomApiFault.ServerError)]
    [InlineData(HttpStatusCode.BadGateway, (int)EnomApiFault.ServerError)]
    [InlineData(HttpStatusCode.ServiceUnavailable, (int)EnomApiFault.ServerError)]
    [InlineData(HttpStatusCode.Forbidden, (int)EnomApiFault.HttpStatus)]
    [InlineData(HttpStatusCode.NotFound, (int)EnomApiFault.HttpStatus)]
    public async Task Response_HttpError_ThrowsWithoutTheRequest(HttpStatusCode status, int fault)
    {
        var harness = new EnomHarness();
        harness.Server.Intercept = _ => new FakeReply(
            status,
            "<html>proxy text with " + FakeEnomServer.Token + "</html>");

        var exception = await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.CheckAvailabilityAsync(
                new RegistrarAvailabilityContext(harness.Connection, "example.com"),
                CancellationToken.None));

        Assert.Equal((EnomApiFault)fault, exception.Fault);
        Assert.Equal((int)status, exception.HttpStatus);
        AssertNoSecrets(exception.Message);
    }

    /// <summary>
    /// An answer that announces a body above the cap is refused without a byte of the body being read.
    /// </summary>
    [Fact]
    public async Task Response_DeclaredLengthAboveTheCap_IsRefusedUnread()
    {
        const long declared = EnomTransport.MaxResponseBytes + 1;
        var body = new CountingStream(declared);
        var plugin = PluginOver(new StubHandler(_ => Answer(body, declared)), TimeProvider.System);

        var exception = await Assert.ThrowsAsync<EnomApiException>(() => CheckAsync(plugin, CancellationToken.None));

        Assert.Equal(EnomApiFault.TooLarge, exception.Fault);
        Assert.Equal(0, body.BytesRead);
    }

    /// <summary>
    /// A body that does not announce its length is read in steps and abandoned once it passes the cap, so an endless
    /// body cannot fill the memory of the host.
    /// </summary>
    [Fact]
    public async Task Response_BodyAboveTheCapWithoutALength_IsAbandonedAtTheCap()
    {
        const long size = 2L * EnomTransport.MaxResponseBytes;
        var body = new CountingStream(size);
        var plugin = PluginOver(new StubHandler(_ => Answer(body, null)), TimeProvider.System);

        var exception = await Assert.ThrowsAsync<EnomApiException>(() => CheckAsync(plugin, CancellationToken.None));

        Assert.Equal(EnomApiFault.TooLarge, exception.Fault);
        Assert.InRange(body.BytesRead, EnomTransport.MaxResponseBytes, size - 1);
    }

    /// <summary>
    /// An answer whose final address is not https on the host that was called, for instance after a redirect the host
    /// client followed, is refused without its body being read.
    /// </summary>
    /// <param name="final">The final address of the answer.</param>
    [Theory]
    [InlineData("https://elsewhere.example.test/interface.asp")]
    [InlineData("http://resellertest.enom.com/interface.asp")]
    [InlineData("https://resellertest.enom.com:8443/interface.asp")]
    public async Task Response_FromAnotherAddress_IsRefusedUnread(string final)
    {
        var body = new CountingStream(100);
        var plugin = PluginOver(
            new StubHandler(
                request =>
                {
                    var response = Answer(body, null);
                    response.RequestMessage = new HttpRequestMessage(request.Method, final);
                    return response;
                }),
            TimeProvider.System);

        var exception = await Assert.ThrowsAsync<EnomApiException>(() => CheckAsync(plugin, CancellationToken.None));

        Assert.Equal(EnomApiFault.RedirectedAway, exception.Fault);
        Assert.Equal(0, body.BytesRead);
    }

    /// <summary>
    /// A call that has waited less than thirty seconds on the plugin clock is still waiting, and one more second makes
    /// it a timeout.
    /// </summary>
    [Fact]
    public async Task Timeout_AfterThirtySeconds_ThrowsTimeout()
    {
        var time = new FakeTimeProvider();
        var pending = CheckAsync(PluginOver(new StubHandler(NeverAnswersAsync), time), CancellationToken.None);

        time.Advance(TimeSpan.FromSeconds(29));

        Assert.False(pending.IsCompleted);
        time.Advance(TimeSpan.FromSeconds(1));
        var exception = await Assert.ThrowsAsync<EnomApiException>(() => pending);
        Assert.Equal(EnomApiFault.Timeout, exception.Fault);
    }

    /// <summary>A cancellation the caller asks for while the call waits stays a cancellation, not a timeout.</summary>
    [Fact]
    public async Task Cancellation_WhileWaiting_StaysACancellation()
    {
        var plugin = PluginOver(new StubHandler(NeverAnswersAsync), new FakeTimeProvider());
        using var source = new CancellationTokenSource();
        var pending = CheckAsync(plugin, source.Token);

        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
    }

    /// <summary>
    /// An answer with several response numbers is a final refusal only when every one is recognised: one the plugin
    /// does not recognise makes it throw, even beside a recognised one.
    /// </summary>
    [Fact]
    public async Task Refusal_RecognisedBesideUnrecognised_Throws()
    {
        var harness = new EnomHarness();
        harness.Server.Intercept = _ => new FakeReply(
            HttpStatusCode.OK,
            FakeEnomServer.Fail(FakeEnomServer.NotHeld, 299999));

        var exception = await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.CheckAvailabilityAsync(
                new RegistrarAvailabilityContext(harness.Connection, "example.com"),
                CancellationToken.None));

        Assert.Equal(EnomApiFault.Unclassified, exception.Fault);
        Assert.Equal(new[] { FakeEnomServer.NotHeld, 299999 }, exception.ResponseNumbers.ToArray());
    }

    /// <summary>A temporary fault beside a recognised refusal throws as transient, so the host retries.</summary>
    [Fact]
    public async Task Refusal_RecognisedBesideSystemFault_ThrowsAsTransient()
    {
        var harness = new EnomHarness();
        harness.Server.Intercept = _ => new FakeReply(
            HttpStatusCode.OK,
            FakeEnomServer.Fail(FakeEnomServer.NotHeld, FakeEnomServer.SystemFault));

        var exception = await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.CheckAvailabilityAsync(
                new RegistrarAvailabilityContext(harness.Connection, "example.com"),
                CancellationToken.None));

        Assert.Equal(EnomApiFault.Transient, exception.Fault);
    }

    /// <summary>A response number that cannot be read is not dropped: it makes the answer throw.</summary>
    [Fact]
    public async Task Refusal_UnreadableResponseNumber_Throws()
    {
        var harness = new EnomHarness();
        harness.Server.Intercept = _ => new FakeReply(
            HttpStatusCode.OK,
            "<interface-response><responses>"
            + "<response><ResponseNumber>316153</ResponseNumber></response>"
            + "<response><ResponseNumber>not-a-number</ResponseNumber></response>"
            + "</responses><ErrCount>2</ErrCount><Done>true</Done></interface-response>");

        var exception = await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.CheckAvailabilityAsync(
                new RegistrarAvailabilityContext(harness.Connection, "example.com"),
                CancellationToken.None));

        Assert.Equal(EnomApiFault.Unclassified, exception.Fault);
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

    /// <summary>Builds a plugin over a handler and a clock.</summary>
    /// <param name="handler">The fake HTTP boundary.</param>
    /// <param name="time">The clock the request timeout runs on.</param>
    /// <returns>The plugin.</returns>
    private static EnomRegistrar PluginOver(HttpMessageHandler handler, TimeProvider time)
    {
        return new EnomRegistrar(
            new FakePanelTransport(handler),
            new ConfigurationBuilder().Build(),
            new RecordingLogger(),
            time);
    }

    /// <summary>Runs an availability check on the connection of the shared fixtures.</summary>
    /// <param name="plugin">The plugin.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>A task that completes when the check has.</returns>
    private static Task CheckAsync(EnomRegistrar plugin, CancellationToken ct)
    {
        return plugin.CheckAvailabilityAsync(
            new RegistrarAvailabilityContext(new EnomHarness().Connection, "example.com"),
            ct);
    }

    /// <summary>Builds a successful answer over a body.</summary>
    /// <param name="body">The body.</param>
    /// <param name="declaredLength">The length the answer announces, or <see langword="null"/> for none.</param>
    /// <returns>The answer.</returns>
    private static HttpResponseMessage Answer(Stream body, long? declaredLength)
    {
        var content = new StreamContent(body);
        content.Headers.ContentLength = declaredLength;
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
    }

    /// <summary>Waits for an answer that never comes, as a network that has gone silent does.</summary>
    /// <param name="request">The request.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Never completes normally.</returns>
    private static async Task<HttpResponseMessage> NeverAnswersAsync(HttpRequestMessage request, CancellationToken ct)
    {
        await Task.Delay(Timeout.InfiniteTimeSpan, ct);
        return new HttpResponseMessage(HttpStatusCode.OK) { RequestMessage = request };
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

    /// <summary>
    /// The plugin reads a 3xx answer and decides itself, so it relies on a client that does not follow redirects;
    /// the SDK contract proves that the kind of client a host hands out returns the redirect as it is.
    /// </summary>
    /// <returns>A task that finishes when the check has run.</returns>
    [Fact]
    public async Task Transport_Client_DoesNotFollowARedirect()
    {
        await PluginHttpContract.AssertRedirectIsNotFollowedAsync(
            () => new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false }));
    }
}
