namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

/// <summary>One request the plugin sent to the fake Enom, captured for assertions.</summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Address">The address of the request as sent, with its query when it has one.</param>
/// <param name="Command">The value of the <c>command</c> parameter, as sent.</param>
/// <param name="Query">
/// Every parameter of the request, from the address and from a form body, names compared without case.
/// </param>
internal sealed record RecordedRequest(
    HttpMethod Method,
    Uri Address,
    string Command,
    IReadOnlyDictionary<string, string> Query)
{
    /// <summary>Gets the host the request was addressed to.</summary>
    public string Host => Address.Host;

    /// <summary>Gets the absolute path of the request, without the query.</summary>
    public string Path => Address.AbsolutePath;
}
