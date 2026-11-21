using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>Talks to Enom about the contacts of a domain.</summary>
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
            .AddContact(EnomParameters.RegistrantPrefix, registrant);
        var envelope = await _transport.SendAsync(account, EnomCommand.Contacts, query, ct);
        return envelope.Failure is { } kind ? EnomAnswer.Failed(kind) : EnomAnswer.Ok();
    }

    /// <summary>Reads a registrant contact. A section with no name and no e-mail address holds no contact.</summary>
    /// <param name="scope">The element that holds the contact fields.</param>
    /// <returns>The contact, or <see langword="null"/> when the section holds none.</returns>
    private static EnomContactDetails? ReadContact(EnomReader scope)
    {
        var first = Field(scope, EnomContactFields.FirstName);
        var last = Field(scope, EnomContactFields.LastName);
        var email = Field(scope, EnomContactFields.EmailAddress);
        if (first is null && last is null && email is null)
        {
            return null;
        }

        return new EnomContactDetails(
            first ?? string.Empty,
            last ?? string.Empty,
            Field(scope, EnomContactFields.OrganizationName),
            email ?? string.Empty,
            Field(scope, EnomContactFields.Phone) ?? string.Empty,
            Field(scope, EnomContactFields.Address1) ?? string.Empty,
            Field(scope, EnomContactFields.Address2),
            Field(scope, EnomContactFields.City) ?? string.Empty,
            Field(scope, EnomContactFields.StateProvince) ?? string.Empty,
            Field(scope, EnomContactFields.PostalCode) ?? string.Empty,
            Field(scope, EnomContactFields.Country) ?? string.Empty);
    }

    /// <summary>Reads one field of a registrant contact, which Enom writes behind the prefix.</summary>
    /// <param name="scope">The element that holds the fields.</param>
    /// <param name="field">The name of the field, without the prefix.</param>
    /// <returns>The value, or <see langword="null"/> when the field is missing or empty.</returns>
    private static string? Field(EnomReader scope, string field)
    {
        return scope.Text(EnomParameters.RegistrantPrefix + field);
    }
}
