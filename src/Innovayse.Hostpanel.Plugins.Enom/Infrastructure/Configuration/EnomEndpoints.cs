using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

/// <summary>
/// The only two addresses the plugin sends requests to: Enom's reseller API in production and in its test environment.
/// The credentials travel in the query string, so the address is never taken from a setting.
/// </summary>
internal static class EnomEndpoints
{
    /// <summary>Enom's production reseller API.</summary>
    public const string Live = "https://reseller.enom.com/interface.asp";

    /// <summary>Enom's test reseller API.</summary>
    public const string Test = "https://resellertest.enom.com/interface.asp";

    /// <summary>Picks the address of an environment.</summary>
    /// <param name="environment">The environment.</param>
    /// <returns>The address, without a query.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="environment"/> is not a defined environment.
    /// </exception>
    public static string For(EnomEnvironment environment)
    {
        return environment switch
        {
            EnomEnvironment.Live => Live,
            EnomEnvironment.Test => Test,
            _ => throw new ArgumentOutOfRangeException(nameof(environment), environment, "Not an Enom environment."),
        };
    }
}
