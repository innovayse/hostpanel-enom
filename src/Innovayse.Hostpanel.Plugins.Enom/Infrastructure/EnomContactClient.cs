using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>Talks to Enom about the contacts and the WHOIS record of a domain.</summary>
internal sealed class EnomContactClient : IEnomContactApi
{
    /// <summary>Sends the commands.</summary>
    private readonly EnomTransport _transport;

    /// <summary>Initializes the client.</summary>
    /// <param name="transport">Sends the commands.</param>
    public EnomContactClient(EnomTransport transport)
    {
        _transport = transport;
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<EnomContacts>> GetContactsAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct)
    {
        var envelope = await _transport.SendAsync(account, EnomCommand.GetContacts, EnomQueries.For(name), ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer<EnomContacts>.Failed(kind);
        }

        var contacts = envelope.Body.RequiredSection(EnomElements.GetContacts);
        var privacy = new EnomPrivacyState(
            contacts.Flag(EnomElements.WppsAllowed) ?? false,
            contacts.Flag(EnomElements.WppsExists) ?? false,
            contacts.Flag(EnomElements.WppsEnabled) ?? false);
        var registrant = contacts.Section(EnomElements.Registrant) is { } section ? ReadContact(section) : null;
        return EnomAnswer<EnomContacts>.Ok(new EnomContacts(registrant, privacy));
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer> SetRegistrantAsync(
        EnomAccount account,
        EnomDomainName name,
        EnomContactDetails registrant,
        CancellationToken ct)
    {
        var query = EnomQueries.For(name)
            .Add(EnomParameters.ContactType, EnomParameters.RegistrantContactType)
            .AddRegistrant(registrant);
        var envelope = await _transport.SendAsync(account, EnomCommand.Contacts, query, ct);
        return envelope.Failure is { } kind ? EnomAnswer.Failed(kind) : EnomAnswer.Ok();
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<EnomWhois>> GetWhoisAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct)
    {
        var envelope = await _transport.SendAsync(account, EnomCommand.GetWhoisContact, EnomQueries.For(name), ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer<EnomWhois>.Failed(kind);
        }

        var body = envelope.Body;
        var contact = ReadContact(body);
        var registrant = contact?.Organization
            ?? (contact is null ? null : $"{contact.FirstName} {contact.LastName}".Trim())
            ?? throw new EnomApiException(EnomApiFault.Malformed, EnomCommand.GetWhoisContact);
        return EnomAnswer<EnomWhois>.Ok(new EnomWhois(
            body.RequiredText(EnomElements.Registrar),
            registrant,
            body.RequiredDate(EnomElements.CreatedDate),
            body.RequiredDate(EnomElements.ExpirationDate)));
    }

    /// <summary>
    /// Reads a registrant contact. The members are written behind the prefix <c>Registrant</c> in the WHOIS answer and
    /// bare in
    /// the contact answer's samples, so both are tried. A section with no name and no e-mail address holds no contact.
    /// </summary>
    /// <param name="scope">The element that holds the contact fields.</param>
    /// <returns>The contact, or <see langword="null"/> when the section holds none.</returns>
    private static EnomContactDetails? ReadContact(EnomReader scope)
    {
        var first = Pick(scope, EnomContactFields.FirstNameShort, EnomContactFields.FirstName);
        var last = Pick(scope, EnomContactFields.LastNameShort, EnomContactFields.LastName);
        var email = Pick(scope, EnomContactFields.EmailAddress);
        if (first is null && last is null && email is null)
        {
            return null;
        }

        return new EnomContactDetails(
            first ?? string.Empty,
            last ?? string.Empty,
            Pick(scope, EnomContactFields.OrganizationName, EnomContactFields.Organization),
            email ?? string.Empty,
            Pick(scope, EnomContactFields.Phone) ?? string.Empty,
            Pick(scope, EnomContactFields.Address1) ?? string.Empty,
            Pick(scope, EnomContactFields.Address2),
            Pick(scope, EnomContactFields.City) ?? string.Empty,
            Pick(scope, EnomContactFields.StateProvince) ?? string.Empty,
            Pick(scope, EnomContactFields.PostalCode) ?? string.Empty,
            Pick(scope, EnomContactFields.Country) ?? string.Empty);
    }

    /// <summary>Reads the first of several field names that has a value, with the prefix and without it.</summary>
    /// <param name="scope">The element that holds the fields.</param>
    /// <param name="fields">The names the field may have, most likely first.</param>
    /// <returns>The value, or <see langword="null"/> when none of the names has one.</returns>
    private static string? Pick(EnomReader scope, params string[] fields)
    {
        return fields
            .SelectMany(field => new[] { EnomParameters.RegistrantPrefix + field, field })
            .Select(scope.Text)
            .FirstOrDefault(text => text is not null);
    }
}
