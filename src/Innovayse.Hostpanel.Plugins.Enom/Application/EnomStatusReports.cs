using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Hostpanel.Sdk.Plugins.Provisioning;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// Turns the answer of the connection test into the report the admin sees on the Integrations page. A detail names the
/// fault and never a credential or a word Enom wrote.
/// </summary>
internal static class EnomStatusReports
{
    /// <summary>Says the connection works against the test environment, so a forgotten switch is not silent.</summary>
    public const string TestEnvironment =
        "Connected to the Enom test environment, where nothing is really registered. "
        + "Switch test mode off to sell domains.";

    /// <summary>Says the connection works against the live account.</summary>
    public const string Live = "Connected to the live Enom account.";

    /// <summary>Says the account id or the token is missing.</summary>
    public const string NotConfigured = "The account id or the API token is not saved.";

    /// <summary>Says Enom refused the credentials.</summary>
    public const string AuthenticationFailed = "Enom refused the account id or the API token.";

    /// <summary>Says Enom gave no usable answer.</summary>
    public const string Unreachable =
        "Enom could not be reached, or the address of this panel is not in the account's list of "
        + "allowed IP addresses.";

    /// <summary>Builds the report of a connection test.</summary>
    /// <param name="test">The answer of the connection test.</param>
    /// <param name="testMode">Whether the test ran against the test environment.</param>
    /// <returns>
    /// Degraded for a working test environment, healthy for a working live account, otherwise unavailable.
    /// </returns>
    public static PluginStatusReport From(PanelConnectionTestResult test, bool testMode)
    {
        return test.Outcome switch
        {
            PanelConnectionOutcome.Connected => testMode
                ? new PluginStatusReport(PluginHealth.Degraded, TestEnvironment)
                : new PluginStatusReport(PluginHealth.Healthy, Live),
            PanelConnectionOutcome.NotConfigured => new PluginStatusReport(PluginHealth.Unavailable, NotConfigured),
            PanelConnectionOutcome.AuthenticationFailed =>
                new PluginStatusReport(PluginHealth.Unavailable, AuthenticationFailed),
            _ => new PluginStatusReport(PluginHealth.Unavailable, Unreachable),
        };
    }
}
