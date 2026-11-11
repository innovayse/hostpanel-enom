using System.Text;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// The WHOIS record of a domain as Enom reports it. The registrant can be a person, so the generated <c>ToString</c>
/// hides it.
/// </summary>
/// <param name="Registrar">The registrar of the name.</param>
/// <param name="Registrant">
/// The registrant's organization, or the registrant's name when there is no organization.
/// </param>
/// <param name="CreatedAt">When the name was first registered, read as UTC.</param>
/// <param name="ExpiresAt">When the registration ends, read as UTC.</param>
internal sealed record EnomWhois(
    string Registrar,
    string Registrant,
    DateTimeOffset CreatedAt,
    DateTimeOffset ExpiresAt)
{
    /// <summary>Prints the record without the registrant, so the generated <c>ToString</c> never reveals it.</summary>
    /// <param name="builder">The builder the generated <c>ToString</c> is assembling.</param>
    /// <returns>Always <see langword="true"/>: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Registrar = ").Append(Registrar);
        builder.Append(", Registrant = ").Append(EnomMask.Text);
        builder.Append(", CreatedAt = ").Append(CreatedAt);
        builder.Append(", ExpiresAt = ").Append(ExpiresAt);
        return true;
    }
}
