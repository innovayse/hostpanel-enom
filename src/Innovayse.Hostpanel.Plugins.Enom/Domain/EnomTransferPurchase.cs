using System.Text;
using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// What the plugin asks Enom to transfer in. The authorization code lets whoever holds it move the domain, so it is a
/// secret and the generated <c>ToString</c> hides it, and the contact is personal data and prints hidden as well.
/// </summary>
/// <param name="Name">The domain name.</param>
/// <param name="AuthorizationCode">The authorization (EPP) code from the current registrar. Secret.</param>
/// <param name="Registrant">The registrant contact.</param>
internal sealed record EnomTransferPurchase(
    EnomDomainName Name,
    string AuthorizationCode,
    EnomContactDetails Registrant)
{
    /// <summary>Prints the record without the code, so the generated <c>ToString</c> never reveals it.</summary>
    /// <param name="builder">The builder the generated <c>ToString</c> is assembling.</param>
    /// <returns>Always <see langword="true"/>: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Name = ").Append(Name.Full);
        builder.Append(", AuthorizationCode = ").Append(SecretMask.Text);
        builder.Append(", Registrant = ").Append(Registrant);
        return true;
    }
}
