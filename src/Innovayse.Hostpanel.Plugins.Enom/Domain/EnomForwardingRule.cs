using System.Text;
using Hostpanel.Sdk.Plugins.Diagnostics;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// One e-mail forwarding rule of a domain at Enom: mail to the alias at the domain goes to the destination. Both can be
/// personal addresses, so the generated <c>ToString</c> prints neither.
/// </summary>
/// <param name="Alias">The mailbox name before the at sign, in lower case.</param>
/// <param name="Destination">The address the mail goes to.</param>
internal sealed record EnomForwardingRule(string Alias, string Destination)
{
    /// <summary>Prints the record without its addresses, so the generated <c>ToString</c> never reveals them.</summary>
    /// <param name="builder">The builder the generated <c>ToString</c> is assembling.</param>
    /// <returns>Always <see langword="true"/>: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Alias = ").Append(SecretMask.Text);
        builder.Append(", Destination = ").Append(SecretMask.Text);
        return true;
    }
}
