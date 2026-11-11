using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Enom.Application.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>The registrant contact of a domain and its WHOIS record.</summary>
internal sealed class EnomContactOperations
{
    /// <summary>The calls to Enom about contacts and the WHOIS record.</summary>
    private readonly IEnomContactApi _contacts;

    /// <summary>Initializes the operations.</summary>
    /// <param name="contacts">The calls to Enom about contacts and the WHOIS record.</param>
    public EnomContactOperations(IEnomContactApi contacts)
    {
        _contacts = contacts;
    }

    /// <summary>Reads the registrant contact Enom holds for a domain.</summary>
    /// <param name="context">The account and the domain.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The contact, not found when there is no domain or no registrant, or a refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<ValueResult<RegistrarContact, RegistrarRefusalReason>> GetContactAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(context.Connection, context.Domain, out var target, out var fault))
        {
            return EnomResults.Fault<RegistrarContact>(fault);
        }

        var answer = await _contacts.GetContactsAsync(target.Account, target.Name, ct);
        if (!answer.Succeeded(out var held, out var failure))
        {
            return EnomResults.Failure<RegistrarContact>(failure);
        }

        return held.Registrant is { } registrant
            ? ValueResult<RegistrarContact, RegistrarRefusalReason>.Done(EnomContactMapper.ToHost(registrant))
            : ValueResult<RegistrarContact, RegistrarRefusalReason>.NotFound();
    }

    /// <summary>Replaces the registrant contact of a domain, unless Enom already holds this contact.</summary>
    /// <param name="context">The account, the domain and the contact.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Done, already applied, not found or a refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<OperationResult<RegistrarRefusalReason>> SetContactAsync(
        RegistrarContactContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryResolve(context.Connection, context.Domain, out var target, out var fault))
        {
            return EnomResults.Fault(fault);
        }

        if (!EnomContactMapper.TryToEnom(context.Contact, out var wanted))
        {
            return OperationResult<RegistrarRefusalReason>.Refused(RegistrarRefusalReason.ContactInvalid);
        }

        var current = await _contacts.GetContactsAsync(target.Account, target.Name, ct);
        if (!current.Succeeded(out var held, out var readFailure))
        {
            return EnomResults.Failure(readFailure);
        }

        if (held.Registrant is { } registrant && registrant.SameAs(wanted))
        {
            return OperationResult<RegistrarRefusalReason>.AlreadyDone();
        }

        var written = await _contacts.SetRegistrantAsync(target.Account, target.Name, wanted, ct);
        return written.Succeeded(out var writeFailure)
            ? OperationResult<RegistrarRefusalReason>.Done()
            : EnomResults.Failure(writeFailure);
    }

    /// <summary>Looks up the WHOIS record of a name.</summary>
    /// <param name="context">The account and the name.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The record, not found when Enom has none for the name, or a refusal.</returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached or answered something the plugin cannot act on.
    /// </exception>
    public async Task<ValueResult<RegistrarWhois, RegistrarRefusalReason>> GetWhoisAsync(
        RegistrarWhoisContext context,
        CancellationToken ct)
    {
        if (!EnomTargets.TryAccount(context.Connection, out var account))
        {
            return EnomResults.Fault<RegistrarWhois>(EnomTargetFault.NotConfigured);
        }

        if (!EnomDomainName.TryParse(context.DomainName, out var name))
        {
            return ValueResult<RegistrarWhois, RegistrarRefusalReason>.NotFound();
        }

        var answer = await _contacts.GetWhoisAsync(account, name, ct);
        return answer.Succeeded(out var whois, out var failure)
            ? ValueResult<RegistrarWhois, RegistrarRefusalReason>.Done(
                new RegistrarWhois(whois.Registrar, whois.Registrant, whois.CreatedAt, whois.ExpiresAt))
            : EnomResults.Failure<RegistrarWhois>(failure);
    }
}
