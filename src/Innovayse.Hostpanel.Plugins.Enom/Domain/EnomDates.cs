using System.Globalization;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// Reads the dates Enom sends. Enom's answers carry no time zone, and different commands write the same moment in
/// different shapes, so every shape is listed here and read as UTC. A text in no listed shape is not guessed at.
/// </summary>
internal static class EnomDates
{
    /// <summary>
    /// The shapes Enom writes dates in: month first with a twelve hour clock, as in the expiry of a domain, and the ISO
    /// like
    /// shapes of its order answers and registry dates.
    /// </summary>
    private static readonly string[] Formats =
    [
        "M/d/yyyy h:mm:ss tt",
        "M/d/yyyy h:mm tt",
        "M/d/yyyy",
        "yyyy-MM-dd HH:mm:ss.fff",
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-ddTHH:mm:ss",
        "yyyy-MM-ddTHH:mm:ss.fff",
        "MMM dd, yyyy",
    ];

    /// <summary>Reads a date.</summary>
    /// <param name="text">The text of a date element.</param>
    /// <param name="value">The moment, as UTC, set when this returns <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when the text is a date in one of the listed shapes.</returns>
    public static bool TryParse(string? text, out DateTimeOffset value)
    {
        return DateTimeOffset.TryParseExact(
            text?.Trim(),
            Formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out value);
    }
}
