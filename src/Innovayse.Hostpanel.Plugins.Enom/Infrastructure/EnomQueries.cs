using System.Globalization;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>The parameter groups that several Enom commands share, written once.</summary>
internal static class EnomQueries
{
    /// <summary>Starts a query for a command about one domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>A query holding the two parts of the name.</returns>
    public static EnomQuery For(EnomDomainName name)
    {
        return new EnomQuery().Add(EnomParameters.Sld, name.Sld).Add(EnomParameters.Tld, name.Tld);
    }

    /// <summary>Adds the fields of one contact, written behind the prefix of its role.</summary>
    /// <param name="query">The query to add to.</param>
    /// <param name="prefix">
    /// The prefix of the role: registrant, technical, administrative or auxiliary billing.
    /// </param>
    /// <param name="contact">The contact.</param>
    /// <returns>The query.</returns>
    public static EnomQuery AddContact(this EnomQuery query, string prefix, EnomContactDetails contact)
    {
        return query
            .Add(prefix + EnomContactFields.FirstName, contact.FirstName)
            .Add(prefix + EnomContactFields.LastName, contact.LastName)
            .AddIfPresent(prefix + EnomContactFields.OrganizationName, contact.Organization)
            .Add(prefix + EnomContactFields.Address1, contact.Address1)
            .AddIfPresent(prefix + EnomContactFields.Address2, contact.Address2)
            .Add(prefix + EnomContactFields.City, contact.City)
            .AddIfPresent(prefix + EnomContactFields.StateProvince, contact.State)
            .AddIfPresent(prefix + EnomContactFields.PostalCode, contact.PostalCode)
            .Add(prefix + EnomContactFields.Country, contact.Country)
            .Add(prefix + EnomContactFields.EmailAddress, contact.Email)
            .Add(prefix + EnomContactFields.Phone, contact.Phone);
    }

    /// <summary>Adds the contacts of the technical, administrative and auxiliary billing roles.</summary>
    /// <param name="query">The query to add to.</param>
    /// <param name="roles">The contacts besides the registrant.</param>
    /// <returns>The query.</returns>
    public static EnomQuery AddRoles(this EnomQuery query, EnomRoleContacts roles)
    {
        return query
            .AddContact(EnomParameters.TechPrefix, roles.Tech)
            .AddContact(EnomParameters.AdminPrefix, roles.Admin)
            .AddContact(EnomParameters.AuxBillingPrefix, roles.AuxBilling);
    }

    /// <summary>
    /// Adds the extended attributes of a top level domain, each as a parameter named by the attribute, which is how
    /// Enom's reference says a purchase takes them.
    /// </summary>
    /// <param name="query">The query to add to.</param>
    /// <param name="attributes">The attributes by the name Enom lists them with.</param>
    /// <returns>The query.</returns>
    public static EnomQuery AddExtendedAttributes(this EnomQuery query, IReadOnlyDictionary<string, string> attributes)
    {
        foreach (var pair in attributes)
        {
            query.Add(pair.Key, pair.Value);
        }

        return query;
    }

    /// <summary>Builds the name of a numbered parameter, such as <c>NS1</c>.</summary>
    /// <param name="prefix">The parameter prefix.</param>
    /// <param name="index">The number, counted from one.</param>
    /// <returns>The parameter name.</returns>
    public static string Numbered(string prefix, int index)
    {
        return prefix + index.ToString(CultureInfo.InvariantCulture);
    }
}
