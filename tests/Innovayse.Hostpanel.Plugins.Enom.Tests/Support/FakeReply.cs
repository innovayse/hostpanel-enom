using System.Net;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

/// <summary>One ready made answer of the fake Enom.</summary>
/// <param name="Status">The HTTP status to answer.</param>
/// <param name="Body">The body to answer.</param>
internal sealed record FakeReply(HttpStatusCode Status, string Body);
