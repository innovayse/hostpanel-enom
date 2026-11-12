using System.Diagnostics.CodeAnalysis;
using Innovayse.Hostpanel.Plugins.Enom.Domain;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// Reads the addresses of an e-mail forwarding rule the way Enom wants them: a mailbox name at the domain, and a
/// destination.
/// </summary>
internal static class EnomForwardingAddresses
{
    /// <summary>The sign between the mailbox name and the domain.</summary>
    private const char AtSign = '@';

    /// <summary>Reads the source of a rule as the mailbox name Enom keys the rule by.</summary>
    /// <param name="source">The address the mail is sent to, or just its mailbox name.</param>
    /// <param name="domain">The domain the rule belongs to.</param>
    /// <param name="alias">The mailbox name in lower case, set when this returns <see langword="true"/>.</param>
    /// <returns>
    /// <see langword="true"/> when the source is a mailbox name Enom accepts, alone or at this very domain;
    /// <see langword="false"/> for an empty or too long name, a name with white space and an address at another domain.
    /// </returns>
    public static bool TryAlias(string source, EnomDomainName domain, [NotNullWhen(true)] out string? alias)
    {
        alias = null;
        var text = source.Trim();
        var at = text.IndexOf(AtSign);
        var name = at < 0 ? text : text[..at];
        if (at >= 0 && !string.Equals(text[(at + 1)..], domain.Full, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (name.Length is 0 or > EnomLimits.MaxForwardingAliasLength
            || name.Any(c => char.IsWhiteSpace(c) || c == AtSign))
        {
            return false;
        }

        alias = name.ToLowerInvariant();
        return true;
    }

    /// <summary>
    /// Tells whether a text can be the destination of a rule: an address with a mailbox name and a host.
    /// </summary>
    /// <param name="destination">The destination.</param>
    /// <returns><see langword="true"/> for one at sign with text on both sides and no white space.</returns>
    public static bool IsDestination(string destination)
    {
        var text = destination.Trim();
        var at = text.IndexOf(AtSign);
        return at > 0 && at < text.Length - 1 && text.IndexOf(AtSign, at + 1) < 0 && !text.Any(char.IsWhiteSpace);
    }
}
