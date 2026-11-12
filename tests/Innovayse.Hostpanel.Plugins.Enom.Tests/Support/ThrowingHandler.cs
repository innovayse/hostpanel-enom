namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

/// <summary>
/// A fake HTTP boundary that fails every request with a given exception, as a network that cannot be reached does.
/// </summary>
internal sealed class ThrowingHandler : HttpMessageHandler
{
    /// <summary>The exception every request fails with.</summary>
    private readonly Exception _failure;

    /// <summary>Initializes the handler.</summary>
    /// <param name="failure">The exception every request fails with.</param>
    public ThrowingHandler(Exception failure)
    {
        _failure = failure;
    }

    /// <summary>Fails the request.</summary>
    /// <param name="request">The request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Never returns normally.</returns>
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        throw _failure;
    }
}
