using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// The privacy service of a domain: Enom's ID Protect. It is bought once and then switched on and off, so putting a
/// domain in the wanted state means reading what the domain has first and doing only the step that is missing.
/// </summary>
internal sealed class EnomPrivacyOperations
{
    /// <summary>Reads the privacy state of a domain.</summary>
    private readonly IEnomContactApi _contacts;

    /// <summary>Buys, switches on and switches off the privacy service.</summary>
    private readonly IEnomServiceApi _services;

    /// <summary>Initializes the operations.</summary>
    /// <param name="contacts">Reads the privacy state of a domain.</param>
    /// <param name="services">Buys, switches on and switches off the privacy service.</param>
    public EnomPrivacyOperations(IEnomContactApi contacts, IEnomServiceApi services)
    {
        _contacts = contacts;
        _services = services;
    }

    /// <summary>Puts the privacy service of a domain in a state and says whether that took a change.</summary>
    /// <param name="target">The account and the domain.</param>
    /// <param name="wanted"><see langword="true"/> for privacy on, <see langword="false"/> for off.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Whether the service was changed or already as wanted, or the recognised refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<EnomAnswer<EnomChange>> EnsureAsync(EnomTarget target, bool wanted, CancellationToken ct)
    {
        var contacts = await _contacts.GetContactsAsync(target.Account, target.Name, ct);
        if (!contacts.Succeeded(out var held, out var failure))
        {
            return EnomAnswer<EnomChange>.Failed(failure);
        }

        var state = held.Privacy;
        if (!wanted)
        {
            return state is { Exists: true, Enabled: true }
                ? Changed(await _services.DisableAsync(target.Account, target.Name, EnomService.WhoisPrivacy, ct))
                : EnomAnswer<EnomChange>.Ok(EnomChange.Unchanged);
        }

        if (state.Enabled)
        {
            return EnomAnswer<EnomChange>.Ok(EnomChange.Unchanged);
        }

        if (state.Exists)
        {
            return Changed(await _services.EnableAsync(target.Account, target.Name, EnomService.WhoisPrivacy, ct));
        }

        return state.Allowed
            ? Changed(await _services.PurchasePrivacyAsync(target.Account, target.Name, ct))
            : EnomAnswer<EnomChange>.Failed(EnomFailureKind.ServiceNotOffered);
    }

    /// <summary>Switches the privacy service of a domain.</summary>
    /// <param name="context">The account, the domain and the wanted state.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// Done when the service was changed, already applied when it was as wanted, otherwise the refusal.
    /// </returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<OperationResult<RegistrarRefusalReason>> SetAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(context.Connection, context.Domain, out var target, out var fault))
        {
            return EnomResults.Fault(fault);
        }

        var result = await EnsureAsync(target, context.Enabled, ct);
        if (!result.Succeeded(out var change, out var failure))
        {
            return EnomResults.Failure(failure);
        }

        return change.WasChanged
            ? OperationResult<RegistrarRefusalReason>.Done()
            : OperationResult<RegistrarRefusalReason>.AlreadyDone();
    }

    /// <summary>Turns the answer of a change into the result that says a change was made.</summary>
    /// <param name="answer">The answer of the change.</param>
    /// <returns>The changed result for success, otherwise the refusal.</returns>
    private static EnomAnswer<EnomChange> Changed(EnomAnswer answer)
    {
        return answer.Succeeded(out var failure)
            ? EnomAnswer<EnomChange>.Ok(EnomChange.Changed)
            : EnomAnswer<EnomChange>.Failed(failure);
    }
}
