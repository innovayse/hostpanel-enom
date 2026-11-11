namespace Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

/// <summary>
/// Which Enom environment the plugin talks to, chosen by the connection's test mode. Values start at 1; 0 is not an
/// environment.
/// </summary>
internal enum EnomEnvironment
{
    /// <summary>Enom's production reseller API: real domains and real balance.</summary>
    Live = 1,

    /// <summary>Enom's test reseller API: a test account with a test balance, nothing is really registered.</summary>
    Test = 2,
}
