using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// The one way every on or off setting is applied: read it, leave it when it is already as wanted, otherwise change it.
/// </summary>
internal static class EnomSwitches
{
    /// <summary>Applies a setting.</summary>
    /// <param name="read">Reads the current state of the setting.</param>
    /// <param name="write">Changes the setting to the wanted state.</param>
    /// <param name="wanted">The wanted state.</param>
    /// <returns>
    /// Already applied when the setting is as wanted, done when it was changed, otherwise the refusal.
    /// </returns>
    public static async Task<OperationResult<RegistrarRefusalReason>> ApplyAsync(
        Func<Task<EnomAnswer<EnomFlag>>> read,
        Func<Task<EnomAnswer>> write,
        bool wanted)
    {
        var current = await read();
        if (!current.Succeeded(out var flag, out var readFailure))
        {
            return EnomResults.Failure(readFailure);
        }

        if (flag.Enabled == wanted)
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var written = await write();
        return written.Succeeded(out var writeFailure)
            ? OperationResult<RegistrarRefusalReason>.Done()
            : EnomResults.Failure(writeFailure);
    }
}
