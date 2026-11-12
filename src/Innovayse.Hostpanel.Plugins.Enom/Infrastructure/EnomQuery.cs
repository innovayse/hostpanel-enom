using System.Globalization;
using System.Text;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>
/// The parameters of one Enom request. They include the credentials, so the printed form of this type names no
/// parameter: nothing that formats it can leak a value.
/// </summary>
internal sealed class EnomQuery
{
    /// <summary>The text Enom reads as on in a switch parameter.</summary>
    private const string On = "1";

    /// <summary>The text Enom reads as off in a switch parameter.</summary>
    private const string Off = "0";

    /// <summary>The media type of a form body.</summary>
    private const string FormMediaType = "application/x-www-form-urlencoded";

    /// <summary>The parameters, in the order they were added.</summary>
    private readonly List<KeyValuePair<string, string>> _pairs = [];

    /// <summary>Adds a text parameter.</summary>
    /// <param name="name">The parameter name.</param>
    /// <param name="value">The value.</param>
    /// <returns>This query.</returns>
    public EnomQuery Add(string name, string value)
    {
        _pairs.Add(new KeyValuePair<string, string>(name, value));
        return this;
    }

    /// <summary>Adds a number parameter.</summary>
    /// <param name="name">The parameter name.</param>
    /// <param name="value">The value.</param>
    /// <returns>This query.</returns>
    public EnomQuery Add(string name, int value)
    {
        return Add(name, value.ToString(CultureInfo.InvariantCulture));
    }

    /// <summary>Adds a parameter Enom reads as a switch: 1 for on, 0 for off.</summary>
    /// <param name="name">The parameter name.</param>
    /// <param name="value">The state.</param>
    /// <returns>This query.</returns>
    public EnomQuery AddFlag(string name, bool value)
    {
        return Add(name, value ? On : Off);
    }

    /// <summary>
    /// Adds a parameter only when it has a value; Enom reads a blank optional parameter as a value, so it is left out.
    /// </summary>
    /// <param name="name">The parameter name.</param>
    /// <param name="value">The value, or <see langword="null"/>.</param>
    /// <returns>This query.</returns>
    public EnomQuery AddIfPresent(string name, string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? this : Add(name, value);
    }

    /// <summary>Adds every parameter of another query.</summary>
    /// <param name="other">The query to copy from.</param>
    /// <returns>This query.</returns>
    public EnomQuery AddAll(EnomQuery other)
    {
        _pairs.AddRange(other._pairs);
        return this;
    }

    /// <summary>Builds the body of a form post, with every name and value escaped.</summary>
    /// <returns>The form content; the caller disposes it, or hands it to a request that does.</returns>
    public StringContent ToFormContent()
    {
        var body = string.Join(
            '&',
            _pairs.Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));
        return new StringContent(body, Encoding.UTF8, FormMediaType);
    }

    /// <summary>Prints the type name and nothing of the parameters.</summary>
    /// <returns>The type name.</returns>
    public override string ToString()
    {
        return nameof(EnomQuery);
    }
}
