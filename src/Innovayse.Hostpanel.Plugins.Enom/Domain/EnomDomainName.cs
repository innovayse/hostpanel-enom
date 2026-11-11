using System.Diagnostics.CodeAnalysis;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// A domain name as Enom addresses it: the second level label and the top level domain, in lower case. Enom takes the
/// two
/// parts as separate parameters, so the split happens once, here, at the first dot. Only names made of ASCII letters,
/// digits and hyphens are accepted; a punycode label is refused because Enom wants an IDN code for it that the plugin
/// does
/// not send.
/// </summary>
internal sealed record EnomDomainName
{
    /// <summary>The prefix of a punycode label.</summary>
    private const string PunycodePrefix = "xn--";

    /// <summary>The separator between labels.</summary>
    private const char LabelSeparator = '.';

    /// <summary>The hyphen, which a label may contain but neither begin nor end with.</summary>
    private const char Hyphen = '-';

    /// <summary>The longest label DNS allows.</summary>
    private const int MaxLabelLength = 63;

    /// <summary>The longest name DNS allows, without the trailing dot.</summary>
    private const int MaxNameLength = 253;

    /// <summary>The fewest labels a registrable name has: a second level label and a top level domain.</summary>
    private const int MinLabels = 2;

    /// <summary>Initializes the name from two parts that are already valid.</summary>
    /// <param name="sld">The second level label.</param>
    /// <param name="tld">The top level domain, which may hold several labels such as <c>co.uk</c>.</param>
    private EnomDomainName(string sld, string tld)
    {
        Sld = sld;
        Tld = tld;
    }

    /// <summary>Gets the second level label, in lower case.</summary>
    public string Sld { get; }

    /// <summary>Gets the top level domain without a leading dot, in lower case; it may hold several labels.</summary>
    public string Tld { get; }

    /// <summary>
    /// Gets the whole name, in lower case: the value the plugin hands back as the registrar reference.
    /// </summary>
    public string Full => $"{Sld}{LabelSeparator}{Tld}";

    /// <summary>Reads a domain name.</summary>
    /// <param name="text">
    /// The name as the host sends it; surrounding white space, a trailing dot and capitals are tolerated.
    /// </param>
    /// <param name="name">The parsed name, set when this returns <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when the text is a name Enom can be asked about.</returns>
    public static bool TryParse(string? text, [NotNullWhen(true)] out EnomDomainName? name)
    {
        name = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var normalized = text.Trim().TrimEnd(LabelSeparator).ToLowerInvariant();
        if (normalized.Length > MaxNameLength)
        {
            return false;
        }

        var labels = normalized.Split(LabelSeparator);
        if (labels.Length < MinLabels || !labels.All(IsValidLabel))
        {
            return false;
        }

        name = new EnomDomainName(labels[0], string.Join(LabelSeparator, labels.Skip(1)));
        return true;
    }

    /// <summary>
    /// Tells whether a label is made of lower case ASCII letters, digits and inner hyphens within the length limit.
    /// </summary>
    /// <param name="label">The label, already in lower case.</param>
    /// <returns><see langword="true"/> for a label Enom accepts.</returns>
    private static bool IsValidLabel(string label)
    {
        if (label.Length is 0 or > MaxLabelLength)
        {
            return false;
        }

        if (label[0] == Hyphen || label[^1] == Hyphen || label.StartsWith(PunycodePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        return label.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or Hyphen);
    }
}
