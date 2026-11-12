namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

/// <summary>
/// A fake HTTP boundary that answers every request with what a function builds, for the tests that need an answer the
/// fake Enom does not give: a body of any size, another final address, or no answer at all.
/// </summary>
internal sealed class StubHandler : HttpMessageHandler
{
    /// <summary>Builds the answer of a request; it may wait on the token as a slow network does.</summary>
    private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _answer;

    /// <summary>Initializes the handler.</summary>
    /// <param name="answer">Builds the answer of a request; it may wait on the token as a slow network does.</param>
    public StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> answer)
    {
        _answer = answer;
    }

    /// <summary>Initializes the handler with an answer that is ready at once.</summary>
    /// <param name="answer">Builds the answer of a request.</param>
    public StubHandler(Func<HttpRequestMessage, HttpResponseMessage> answer)
        : this((request, _) => Task.FromResult(answer(request)))
    {
    }

    /// <summary>Answers the request; an answer that names no request gets this one, as a real client does.</summary>
    /// <param name="request">The request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The answer.</returns>
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var response = await _answer(request, cancellationToken);
        response.RequestMessage ??= request;
        return response;
    }
}
