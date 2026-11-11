namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

/// <summary>One request the plugin sent to the fake Enom, captured for assertions.</summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Host">The host the request was addressed to.</param>
/// <param name="Path">The absolute path of the request, without the query.</param>
/// <param name="Command">The value of the <c>command</c> parameter, as sent.</param>
/// <param name="Query">Every query parameter, names compared without case.</param>
internal sealed record RecordedRequest(
    HttpMethod Method,
    string Host,
    string Path,
    string Command,
    IReadOnlyDictionary<string, string> Query);
