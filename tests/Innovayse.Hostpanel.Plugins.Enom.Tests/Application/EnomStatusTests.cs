using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Innovayse.Hostpanel.Plugins.Enom.Application;
using Innovayse.Hostpanel.Plugins.Enom.Tests.Support;
using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Application;

/// <summary>
/// The status the Integrations page shows: the connection test run with the saved settings, reported in the SDK's
/// terms.
/// </summary>
public sealed class EnomStatusTests
{
    /// <summary>The prefix of every saved setting key of this plugin.</summary>
    private const string KeyPrefix = "integration:enom:";

    /// <summary>Builds a plugin that reads the given saved settings and talks to a fresh fake Enom.</summary>
    /// <param name="server">The fake Enom, set for the test to arrange and inspect.</param>
    /// <param name="settings">The saved settings by key, without the prefix.</param>
    /// <returns>The plugin.</returns>
    private static EnomRegistrar Plugin(out FakeEnomServer server, Dictionary<string, string?> settings)
    {
        server = new FakeEnomServer();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(settings.ToDictionary(pair => KeyPrefix + pair.Key, pair => pair.Value))
            .Build();
        return new EnomRegistrar(new FakePanelTransport(server), configuration, new RecordingLogger());
    }

    /// <summary>Builds the saved settings of the account the fake accepts.</summary>
    /// <param name="testMode">The saved test mode text, or <see langword="null"/> when none is saved.</param>
    /// <returns>The settings.</returns>
    private static Dictionary<string, string?> Saved(string? testMode)
    {
        return new Dictionary<string, string?>
        {
            [EnomConfigKeys.AccountId] = FakeEnomServer.Uid,
            [EnomConfigKeys.ApiKey] = FakeEnomServer.Token,
            [EnomConfigKeys.TestMode] = testMode,
        };
    }

    /// <summary>A working live account is healthy and the detail says it is live.</summary>
    [Fact]
    public async Task GetStatus_LiveAccountThatWorks_IsHealthy()
    {
        var plugin = Plugin(out var server, Saved("false"));

        var report = await plugin.GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Healthy, report.Health);
        Assert.Equal(EnomStatusReports.Live, report.Detail);
        Assert.Equal(1, server.Count("GetBalance"));
    }

    /// <summary>
    /// A working account in test mode, saved or left to the default, is degraded and the detail says nothing is really
    /// registered, so a forgotten switch is seen.
    /// </summary>
    /// <param name="testMode">The saved test mode text, or <see langword="null"/> for none.</param>
    [Theory]
    [InlineData("true")]
    [InlineData(null)]
    public async Task GetStatus_TestMode_IsDegradedWithAWarning(string? testMode)
    {
        var plugin = Plugin(out _, Saved(testMode));

        var report = await plugin.GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Degraded, report.Health);
        Assert.Equal(EnomStatusReports.TestEnvironment, report.Detail);
    }

    /// <summary>Missing credentials are unavailable and nothing is sent.</summary>
    [Fact]
    public async Task GetStatus_NothingSaved_IsUnavailableWithoutARequest()
    {
        var plugin = Plugin(out var server, new Dictionary<string, string?>());

        var report = await plugin.GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Unavailable, report.Health);
        Assert.Equal(EnomStatusReports.NotConfigured, report.Detail);
        Assert.Empty(server.Requests);
    }

    /// <summary>A refused token is unavailable and the detail does not repeat the credentials.</summary>
    [Fact]
    public async Task GetStatus_WrongToken_IsUnavailableAndRevealsNoSecret()
    {
        var settings = Saved("false");
        settings[EnomConfigKeys.ApiKey] = "wrong-token-9999";
        var plugin = Plugin(out _, settings);

        var report = await plugin.GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Unavailable, report.Health);
        Assert.Equal(EnomStatusReports.AuthenticationFailed, report.Detail);
        Assert.DoesNotContain("wrong-token-9999", report.Detail, StringComparison.Ordinal);
        Assert.DoesNotContain(FakeEnomServer.Uid, report.Detail, StringComparison.Ordinal);
    }

    /// <summary>An Enom that does not answer is unavailable, not an exception.</summary>
    [Fact]
    public async Task GetStatus_Unreachable_IsUnavailable()
    {
        var plugin = Plugin(out var server, Saved("false"));
        server.Intercept = _ => new FakeReply(HttpStatusCode.ServiceUnavailable, "down");

        var report = await plugin.GetStatusAsync(CancellationToken.None);

        Assert.Equal(PluginHealth.Unavailable, report.Health);
        Assert.Equal(EnomStatusReports.Unreachable, report.Detail);
    }

    /// <summary>The plugin offers the status capability the Integrations page looks for.</summary>
    [Fact]
    public void Registrar_ImplementsThePluginStatusInterface()
    {
        Assert.True(typeof(IPluginStatus).IsAssignableFrom(typeof(EnomRegistrar)));
    }
}
