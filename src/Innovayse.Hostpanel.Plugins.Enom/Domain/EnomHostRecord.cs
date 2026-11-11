using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// One host record of a zone Enom hosts. Enom replaces a whole zone at a time, so the plugin always carries every
/// record
/// it read, the types it does not show the host included, and writes the same set back.
/// </summary>
/// <param name="Type">The record type.</param>
/// <param name="Name">The host name relative to the zone; <c>@</c> is the zone itself.</param>
/// <param name="Address">The record's value: an address, a name, a URL or a text.</param>
/// <param name="Preference">
/// The preference of a mail exchanger record, or <see langword="null"/> for any other type or when Enom did not say.
/// </param>
internal sealed record EnomHostRecord(EnomHostType Type, string Name, string Address, int? Preference)
{
    /// <summary>The preference Enom gives a mail exchanger record that has none.</summary>
    public const int DefaultMxPreference = 10;

    /// <summary>The character that ends a fully qualified name in a record value.</summary>
    private const char RootDot = '.';

    /// <summary>
    /// Tells whether another record is the same record: the same type, host name and value, and for a mail exchanger
    /// the same preference.
    /// </summary>
    /// <param name="other">The record to compare with.</param>
    /// <returns><see langword="true"/> when the two are the same record.</returns>
    public bool Matches(EnomHostRecord other)
    {
        if (Type != other.Type || !string.Equals(Name.Trim(), other.Name.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (Type == EnomHostType.Mx && (Preference ?? DefaultMxPreference) != (other.Preference ?? DefaultMxPreference))
        {
            return false;
        }

        return string.Equals(AddressKey(), other.AddressKey(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Builds the form of the value that records are compared by. A trailing dot on a name does not change the name,
    /// and
    /// names, mail hosts and IPv6 addresses do not depend on capitals; the comparison is made case-insensitive for the
    /// text type too, which is the safe side for finding a record to change.
    /// </summary>
    /// <returns>The value without surrounding white space and, for a name, without a trailing dot.</returns>
    private string AddressKey()
    {
        var value = Address.Trim();
        return Type is EnomHostType.Cname or EnomHostType.Mx ? value.TrimEnd(RootDot) : value;
    }
}
