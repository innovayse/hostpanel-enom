using Hostpanel.Sdk.Plugins.Provisioning;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

/// <summary>
/// The host's transport as the tests see it: a client with no base address that sends everything to the fake Enom.
/// </summary>
internal sealed class FakePanelTransport : IPanelTransport
{
    /// <summary>The fake Enom every client talks to.</summary>
    private readonly HttpMessageHandler _handler;

    /// <summary>Initializes the transport.</summary>
    /// <param name="handler">The fake Enom every client talks to.</param>
    public FakePanelTransport(HttpMessageHandler handler)
    {
        _handler = handler;
    }

    /// <inheritdoc/>
    public HttpClient CreateClient()
    {
        // The handler is shared by every client of a test, so a client must not dispose it.
        return new HttpClient(_handler, disposeHandler: false);
    }
}
