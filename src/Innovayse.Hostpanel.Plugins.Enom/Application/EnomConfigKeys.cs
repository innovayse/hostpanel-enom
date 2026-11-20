namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// The keys of the settings declared in <c>plugin.json</c>, written once. The host builds the connection of every call
/// from them; the plugin reads them itself only for the status check, which has no connection to take them from.
/// </summary>
internal static class EnomConfigKeys
{
    /// <summary>The login id of the reseller account.</summary>
    public const string AccountId = "account_id";

    /// <summary>The API token of the account. Secret.</summary>
    public const string ApiKey = "api_key";

    /// <summary>The switch that sends every call to Enom's test environment.</summary>
    public const string TestMode = "test_mode";

    /// <summary>The test mode switch while the admin has not saved one, as <c>plugin.json</c> declares it.</summary>
    public const bool TestModeDefault = true;
}
