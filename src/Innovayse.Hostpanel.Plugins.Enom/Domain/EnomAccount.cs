using System.Text;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// The Enom reseller account a call runs against. The login and the API token travel in the query string of every Enom
/// request, so both are secrets: the generated <c>ToString</c> prints neither, and nothing may log, report or put them
/// in
/// an exception.
/// </summary>
/// <param name="Uid">The reseller account id (the <c>uid</c> parameter). Secret.</param>
/// <param name="Token">The API token (the <c>pw</c> parameter). Secret.</param>
/// <param name="Environment">Which Enom environment the credentials belong to.</param>
internal sealed record EnomAccount(string Uid, string Token, EnomEnvironment Environment)
{
    /// <summary>Prints the record without its secrets, so the generated <c>ToString</c> never reveals them.</summary>
    /// <param name="builder">The builder the generated <c>ToString</c> is assembling.</param>
    /// <returns>Always <see langword="true"/>: members are written.</returns>
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Environment = ").Append(Environment);
        return true;
    }
}
