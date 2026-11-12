namespace Innovayse.Hostpanel.Plugins.Enom.Application.Enums;

/// <summary>
/// Why a call from the host could not be turned into a call to Enom before anything was sent. Values start at 1; 0 is
/// not a fault.
/// </summary>
internal enum EnomTargetFault
{
    /// <summary>The connection holds no account id or no API token, so there is nothing to sign in with.</summary>
    NotConfigured = 1,

    /// <summary>The domain name is not one Enom can be asked about, so the account cannot hold it.</summary>
    InvalidName = 2,
}
