using System.Globalization;
using System.Xml.Linq;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>
/// Reads values out of an element of an Enom answer. Element names are compared without regard to case, because Enom
/// does not write them the same way in every command. A value that is missing where the plugin needs one, or that holds
/// something outside what the plugin understands, is an <see cref="EnomApiException"/>: the plugin does not guess.
/// </summary>
internal sealed class EnomReader
{
    /// <summary>The words Enom writes for yes.</summary>
    private static readonly string[] YesWords = ["true", "1", "yes"];

    /// <summary>The words Enom writes for no.</summary>
    private static readonly string[] NoWords = ["false", "0", "no"];

    /// <summary>The element read from.</summary>
    private readonly XElement _scope;

    /// <summary>The command the answer belongs to, named in the exception of a value that cannot be read.</summary>
    private readonly EnomCommand _command;

    /// <summary>Initializes the reader.</summary>
    /// <param name="scope">The element to read from.</param>
    /// <param name="command">The command the answer belongs to.</param>
    public EnomReader(XElement scope, EnomCommand command)
    {
        _scope = scope;
        _command = command;
    }

    /// <summary>Finds a nested element by the names on the way to it.</summary>
    /// <param name="path">The element names, outermost first.</param>
    /// <returns>A reader on the element, or <see langword="null"/> when there is no such element.</returns>
    public EnomReader? Section(params string[] path)
    {
        var element = _scope;
        foreach (var name in path)
        {
            var next = element.Elements().FirstOrDefault(child => Is(child, name));
            if (next is null)
            {
                return null;
            }

            element = next;
        }

        return new EnomReader(element, _command);
    }

    /// <summary>Finds a nested element that the answer must have.</summary>
    /// <param name="path">The element names, outermost first.</param>
    /// <returns>A reader on the element.</returns>
    /// <exception cref="EnomApiException">The element is missing.</exception>
    public EnomReader RequiredSection(params string[] path)
    {
        return Section(path) ?? throw new EnomApiException(EnomApiFault.Malformed, _command);
    }

    /// <summary>Lists the child elements with a name.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>A reader for each such element, in document order.</returns>
    public IReadOnlyList<EnomReader> Sections(string name)
    {
        return _scope.Elements()
            .Where(child => Is(child, name))
            .Select(child => new EnomReader(child, _command))
            .ToList();
    }

    /// <summary>Reads the text of a child element.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>The trimmed text, or <see langword="null"/> when there is no such element or it is empty.</returns>
    public string? Text(string name)
    {
        var text = _scope.Elements().FirstOrDefault(child => Is(child, name))?.Value.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    /// <summary>Reads the text of a child element the answer must have.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>The trimmed text.</returns>
    /// <exception cref="EnomApiException">The element is missing or empty.</exception>
    public string RequiredText(string name)
    {
        return Text(name) ?? throw new EnomApiException(EnomApiFault.Malformed, _command);
    }

    /// <summary>Reads the text of the element itself.</summary>
    /// <returns>The trimmed text, or <see langword="null"/> when it is empty.</returns>
    public string? Value()
    {
        var text = _scope.Value.Trim();
        return string.IsNullOrEmpty(text) ? null : text;
    }

    /// <summary>Reads a yes or no child element.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>The state, or <see langword="null"/> when there is no such element or it is empty.</returns>
    /// <exception cref="EnomApiException">The element holds something that is not yes or no.</exception>
    public bool? Flag(string name)
    {
        var text = Text(name);
        if (text is null)
        {
            return null;
        }

        if (YesWords.Contains(text, StringComparer.OrdinalIgnoreCase))
        {
            return true;
        }

        return NoWords.Contains(text, StringComparer.OrdinalIgnoreCase)
            ? false
            : throw new EnomApiException(EnomApiFault.UnknownValue, _command);
    }

    /// <summary>Reads a yes or no child element the answer must have.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>The state.</returns>
    /// <exception cref="EnomApiException">The element is missing or holds something that is not yes or no.</exception>
    public bool RequiredFlag(string name)
    {
        return Flag(name) ?? throw new EnomApiException(EnomApiFault.Malformed, _command);
    }

    /// <summary>Reads a whole number child element.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>The number, or <see langword="null"/> when there is no such element or it is empty.</returns>
    /// <exception cref="EnomApiException">The element holds something that is not a whole number.</exception>
    public long? Number(string name)
    {
        var text = Text(name);
        if (text is null)
        {
            return null;
        }

        return long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new EnomApiException(EnomApiFault.UnknownValue, _command);
    }

    /// <summary>Reads a whole number child element the answer must have.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>The number.</returns>
    /// <exception cref="EnomApiException">
    /// The element is missing or holds something that is not a whole number.
    /// </exception>
    public long RequiredNumber(string name)
    {
        return Number(name) ?? throw new EnomApiException(EnomApiFault.Malformed, _command);
    }

    /// <summary>Reads a whole number child element that fits an int.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>The number, or <see langword="null"/> when there is no such element or it is empty.</returns>
    /// <exception cref="EnomApiException">The element holds something that is not a whole number.</exception>
    public int? Integer(string name)
    {
        return Number(name) is { } value ? (int)Math.Min(value, int.MaxValue) : null;
    }

    /// <summary>Reads a decimal amount child element, such as a price.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>The amount, or <see langword="null"/> when there is no such element or it is empty.</returns>
    /// <exception cref="EnomApiException">The element holds something that is not a plain decimal number.</exception>
    public decimal? Amount(string name)
    {
        var text = Text(name);
        if (text is null)
        {
            return null;
        }

        return decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new EnomApiException(EnomApiFault.UnknownValue, _command);
    }

    /// <summary>Reads a date child element.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>The moment, or <see langword="null"/> when there is no such element or it is empty.</returns>
    /// <exception cref="EnomApiException">The element holds a date in no shape the plugin knows.</exception>
    public DateTimeOffset? Date(string name)
    {
        var text = Text(name);
        if (text is null)
        {
            return null;
        }

        return EnomDates.TryParse(text, out var value)
            ? value
            : throw new EnomApiException(EnomApiFault.UnknownValue, _command);
    }

    /// <summary>Reads a date child element the answer must have.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>The moment.</returns>
    /// <exception cref="EnomApiException">
    /// The element is missing or holds a date in no shape the plugin knows.
    /// </exception>
    public DateTimeOffset RequiredDate(string name)
    {
        return Date(name) ?? throw new EnomApiException(EnomApiFault.Malformed, _command);
    }

    /// <summary>Lists every element anywhere below this one that has a name.</summary>
    /// <param name="name">The element name.</param>
    /// <returns>The trimmed texts of the elements, in document order.</returns>
    public IReadOnlyList<string> AllTexts(string name)
    {
        return _scope.Descendants()
            .Where(element => Is(element, name))
            .Select(element => element.Value.Trim())
            .ToList();
    }

    /// <summary>Tells whether an element has a name, without regard to case.</summary>
    /// <param name="element">The element.</param>
    /// <param name="name">The name.</param>
    /// <returns><see langword="true"/> when the names are the same.</returns>
    private static bool Is(XElement element, string name)
    {
        return string.Equals(element.Name.LocalName, name, StringComparison.OrdinalIgnoreCase);
    }
}
