using System.Diagnostics.CodeAnalysis;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Enom.Application.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// Turns what the host sends into what the plugin works with: the Enom account out of the connection and the Enom
/// domain
/// name out of the host's name. The endpoint is chosen by the connection's test mode alone; an address the admin saved
/// is
/// never used, because the credentials travel in the query string and must only ever reach Enom's own two hosts.
/// </summary>
internal static class EnomTargets
{
    /// <summary>Reads the account out of a connection.</summary>
    /// <param name="connection">The registrar account the host sends with every call.</param>
    /// <param name="account">The account, set when this returns <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when the connection holds an account id and an API token.</returns>
    public static bool TryAccount(RegistrarConnection connection, [NotNullWhen(true)] out EnomAccount? account)
    {
        account = null;
        if (string.IsNullOrWhiteSpace(connection.AccountName) || string.IsNullOrWhiteSpace(connection.ApiKey))
        {
            return false;
        }

        account = new EnomAccount(
            connection.AccountName.Trim(),
            connection.ApiKey.Trim(),
            connection.TestMode ? EnomEnvironment.Test : EnomEnvironment.Live);
        return true;
    }

    /// <summary>Reads the account and the domain out of what the host sends.</summary>
    /// <param name="connection">The registrar account.</param>
    /// <param name="domain">The domain the host addresses.</param>
    /// <param name="target">The target, set when this returns <see langword="true"/>.</param>
    /// <param name="fault">Why there is no target, set when this returns <see langword="false"/>.</param>
    /// <returns><see langword="true"/> when both are usable.</returns>
    public static bool TryResolve(
        RegistrarConnection connection,
        RegistrarDomain domain,
        [NotNullWhen(true)] out EnomTarget? target,
        out EnomTargetFault fault)
    {
        target = null;
        fault = default;
        if (!TryAccount(connection, out var account))
        {
            fault = EnomTargetFault.NotConfigured;
            return false;
        }

        if (!EnomDomainName.TryParse(domain.Name, out var name))
        {
            fault = EnomTargetFault.InvalidName;
            return false;
        }

        target = new EnomTarget(account, name);
        return true;
    }
}
