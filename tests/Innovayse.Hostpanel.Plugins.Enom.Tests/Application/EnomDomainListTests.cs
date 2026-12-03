using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Application;

/// <summary>The list of the domains of the account, read page by page for an import.</summary>
public sealed class EnomDomainListTests
{
    /// <summary>The number of domains one page of Enom's list holds, as the plugin asks for it.</summary>
    private const int PageSize = 100;

    /// <summary>A short list is one page that names every domain with its expiry and no next page.</summary>
    [Fact]
    public async Task ListDomains_ShortList_IsOnePage()
    {
        var harness = new EnomHarness();
        var held = harness.Server.Hold("alpha.com");
        harness.Server.Hold("beta.co.uk");

        var result = await harness.Plugin.ListDomainsAsync(
            new RegistrarDomainListContext(harness.Connection, null),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Succeeded, result.Outcome);
        var page = Assert.IsType<RegistrarDomainPage>(result.Value);
        Assert.Null(page.NextCursor);
        Assert.Equal(new[] { "alpha.com", "beta.co.uk" }, page.Domains.Select(domain => domain.Domain.Name).ToArray());
        Assert.All(page.Domains, domain => Assert.Equal(domain.Domain.Name, domain.Domain.RegistrarRef));
        Assert.Equal(held.Expires, page.Domains[0].ExpiresAt);
    }

    /// <summary>Following the cursor to the end returns every domain exactly once, in pages of the size Enom allows.</summary>
    [Fact]
    public async Task ListDomains_FollowingTheCursor_ReturnsEveryDomainOnce()
    {
        var harness = new EnomHarness();
        const int total = PageSize + 30;
        for (var index = 0; index < total; index++)
        {
            harness.Server.Hold($"name{index:D3}.com");
        }

        var names = new List<string>();
        string? cursor = null;
        var pages = 0;
        do
        {
            var result = await harness.Plugin.ListDomainsAsync(
                new RegistrarDomainListContext(harness.Connection, cursor),
                CancellationToken.None);
            var page = Assert.IsType<RegistrarDomainPage>(result.Value);
            names.AddRange(page.Domains.Select(domain => domain.Domain.Name));
            cursor = page.NextCursor;
            pages++;
        }
        while (cursor is not null);

        Assert.Equal(2, pages);
        Assert.Equal(total, names.Count);
        Assert.Equal(total, names.Distinct().Count());
        Assert.All(
            harness.Server.Requests.Where(request => request.Command == "GetDomains"),
            request => Assert.Equal("100", request.Query["Display"]));
    }

    /// <summary>An account with no domains answers one empty page, not an error.</summary>
    [Fact]
    public async Task ListDomains_EmptyAccount_IsAnEmptyPage()
    {
        var harness = new EnomHarness();

        var result = await harness.Plugin.ListDomainsAsync(
            new RegistrarDomainListContext(harness.Connection, null),
            CancellationToken.None);

        var page = Assert.IsType<RegistrarDomainPage>(result.Value);
        Assert.Empty(page.Domains);
        Assert.Null(page.NextCursor);
    }

    /// <summary>A name the plugin cannot address, such as a punycode label, is left out instead of failing the import.</summary>
    [Fact]
    public async Task ListDomains_PunycodeName_IsLeftOut()
    {
        var harness = new EnomHarness();
        harness.Server.Hold("plain.com");
        harness.Server.Hold("xn--bcher-kva.com");

        var result = await harness.Plugin.ListDomainsAsync(
            new RegistrarDomainListContext(harness.Connection, null),
            CancellationToken.None);

        var page = Assert.IsType<RegistrarDomainPage>(result.Value);
        Assert.Equal("plain.com", Assert.Single(page.Domains).Domain.Name);
    }

    /// <summary>A cursor the plugin did not hand out is refused and nothing is sent to Enom.</summary>
    [Theory]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("")]
    public async Task ListDomains_BadCursor_IsRefusedWithoutARequest(string cursor)
    {
        var harness = new EnomHarness();

        var result = await harness.Plugin.ListDomainsAsync(
            new RegistrarDomainListContext(harness.Connection, cursor),
            CancellationToken.None);

        Assert.Equal(PanelOperationOutcome.Refused, result.Outcome);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>A connection with no credentials is refused as access denied and sends nothing.</summary>
    [Fact]
    public async Task ListDomains_NotConfigured_IsRefusedWithoutARequest()
    {
        var harness = new EnomHarness();
        var connection = new RegistrarConnection(null, null, null, null, true);

        var result = await harness.Plugin.ListDomainsAsync(
            new RegistrarDomainListContext(connection, null),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.AccessDenied, result.Reason);
        Assert.Empty(harness.Server.Requests);
    }

    /// <summary>Refused credentials are a refusal, and the answer never carries what Enom wrote.</summary>
    [Fact]
    public async Task ListDomains_RefusedCredentials_IsAccessDenied()
    {
        var harness = new EnomHarness();
        var connection = harness.Connection with { ApiKey = "wrong-token" };

        var result = await harness.Plugin.ListDomainsAsync(
            new RegistrarDomainListContext(connection, null),
            CancellationToken.None);

        Assert.Equal(RegistrarRefusalReason.AccessDenied, result.Reason);
    }

    /// <summary>A next position that does not move past the page just read throws instead of looping for ever.</summary>
    [Fact]
    public async Task ListDomains_NextPositionDoesNotAdvance_Throws()
    {
        var harness = new EnomHarness();
        harness.Server.Hold("alpha.com");
        harness.Server.Intercept = request => request.Command == "GetDomains"
            ? new FakeReply(
                System.Net.HttpStatusCode.OK,
                FakeEnomServer.Ok(
                    "<domain-list><domain><sld>alpha</sld><tld>com</tld>"
                    + "<expiration-date>1/1/2027 9:30:00 AM</expiration-date></domain></domain-list>"
                    + "<NextRecords>1</NextRecords>"))
            : null;

        await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.ListDomainsAsync(
                new RegistrarDomainListContext(harness.Connection, null),
                CancellationToken.None));
    }

    /// <summary>An entry with no expiry is listed with no date, and an entry with no name is an unreadable answer.</summary>
    [Fact]
    public async Task ListDomains_EntryShapes_AreReadStrictly()
    {
        var harness = new EnomHarness();
        harness.Server.Intercept = request => request.Command == "GetDomains"
            ? new FakeReply(
                System.Net.HttpStatusCode.OK,
                FakeEnomServer.Ok("<domain-list><domain><sld>alpha</sld><tld>com</tld></domain></domain-list>"))
            : null;

        var result = await harness.Plugin.ListDomainsAsync(
            new RegistrarDomainListContext(harness.Connection, null),
            CancellationToken.None);

        Assert.Null(Assert.IsType<RegistrarDomainPage>(result.Value).Domains[0].ExpiresAt);

        harness.Server.Intercept = request => request.Command == "GetDomains"
            ? new FakeReply(
                System.Net.HttpStatusCode.OK,
                FakeEnomServer.Ok("<domain-list><domain><tld>com</tld></domain></domain-list>"))
            : null;

        await Assert.ThrowsAsync<EnomApiException>(
            () => harness.Plugin.ListDomainsAsync(
                new RegistrarDomainListContext(harness.Connection, null),
                CancellationToken.None));
    }
}
