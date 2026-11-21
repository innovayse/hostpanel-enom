namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// The one rule that decides whether the extended attributes a host sends fit what Enom lists for a top level domain,
/// and that names each of them the way Enom lists it.
/// </summary>
internal static class EnomExtendedAttributeRules
{
    /// <summary>
    /// Matches the given attributes with what the top level domain asks for and names each one as Enom lists it.
    /// </summary>
    /// <param name="known">The attributes Enom lists for the top level domain.</param>
    /// <param name="given">The attributes the host sent, by name; a name is matched without regard to case.</param>
    /// <param name="resolved">
    /// The given values by the name Enom lists, set when this returns <see langword="true"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when every required attribute is given, every given attribute is known and has a value,
    /// no two given names match the same attribute, and a value of an attribute with a fixed set of options is one of
    /// them; <see langword="false"/> otherwise.
    /// </returns>
    public static bool TryResolve(
        IReadOnlyList<EnomExtendedAttribute> known,
        IReadOnlyDictionary<string, string> given,
        out IReadOnlyDictionary<string, string> resolved)
    {
        var byListedName = new Dictionary<string, string>(StringComparer.Ordinal);
        resolved = byListedName;
        foreach (var pair in given)
        {
            var attribute = known.FirstOrDefault(
                candidate => string.Equals(candidate.Name, pair.Key, StringComparison.OrdinalIgnoreCase));
            if (attribute is null
                || string.IsNullOrWhiteSpace(pair.Value)
                || !AllowsValue(attribute, pair.Value)
                || !byListedName.TryAdd(attribute.Name, pair.Value))
            {
                return false;
            }
        }

        return known.Where(attribute => attribute.Required).All(attribute => byListedName.ContainsKey(attribute.Name));
    }

    /// <summary>Tells whether an attribute takes a value.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <param name="value">The value.</param>
    /// <returns>
    /// <see langword="true"/> when the attribute takes free text or the value is one of its options.
    /// </returns>
    private static bool AllowsValue(EnomExtendedAttribute attribute, string value)
    {
        return attribute.Options.Count == 0
            || attribute.Options.Any(option => string.Equals(option, value, StringComparison.OrdinalIgnoreCase));
    }
}
