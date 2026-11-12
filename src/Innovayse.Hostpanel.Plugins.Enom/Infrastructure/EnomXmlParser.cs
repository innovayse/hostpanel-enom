using System.Xml;
using System.Xml.Linq;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>
/// Reads the XML document Enom answers. The document comes from the network, so DTD processing is prohibited and no
/// external resource is ever resolved, and the size is capped: a document that asks for either is not Enom's.
/// </summary>
internal static class EnomXmlParser
{
    /// <summary>
    /// The most characters an answer may hold; the largest legitimate answers are lists of domains or records.
    /// </summary>
    private const long MaxCharacters = 4_000_000;

    /// <summary>The settings every answer is read with.</summary>
    private static readonly XmlReaderSettings Settings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        MaxCharactersInDocument = MaxCharacters,
        IgnoreComments = true,
        IgnoreProcessingInstructions = true,
    };

    /// <summary>Reads an answer.</summary>
    /// <param name="stream">The body of the HTTP answer.</param>
    /// <param name="command">The command the answer belongs to.</param>
    /// <returns>The answer, with no failure set: classifying a refusal is the caller's business.</returns>
    /// <exception cref="EnomApiException">
    /// The body is not the XML document of Enom's API, says it did not arrive whole, or holds a response number the
    /// plugin cannot read.
    /// </exception>
    public static EnomEnvelope Parse(Stream stream, EnomCommand command)
    {
        XDocument document;
        try
        {
            using var reader = XmlReader.Create(stream, Settings);
            document = XDocument.Load(reader);
        }
        catch (XmlException)
        {
            throw new EnomApiException(EnomApiFault.Malformed, command);
        }

        if (document.Root is not { } root
            || !string.Equals(root.Name.LocalName, EnomElements.Root, StringComparison.OrdinalIgnoreCase))
        {
            throw new EnomApiException(EnomApiFault.Malformed, command);
        }

        var body = new EnomReader(root, command);
        var errorCount = body.RequiredNumber(EnomElements.ErrorCount);
        if (!string.Equals(body.Text(EnomElements.Done), EnomElements.DoneValue, StringComparison.OrdinalIgnoreCase))
        {
            throw new EnomApiException(EnomApiFault.Incomplete, command);
        }

        var numbers = new List<int>();
        foreach (var text in body.AllTexts(EnomElements.ResponseNumber))
        {
            if (!EnomResponseNumber.TryParse(text, out var number))
            {
                // A number that cannot be read must not drop out of the list: the others could then look like the whole
                // answer.
                throw new EnomApiException(EnomApiFault.Unclassified, command, null, numbers);
            }

            numbers.Add(number.Value);
        }

        var rrpCode = body.Number(EnomElements.RrpCode);
        return new EnomEnvelope(
            body,
            (int)Math.Min(errorCount, int.MaxValue),
            numbers,
            rrpCode is { } code ? (int)Math.Min(code, int.MaxValue) : null,
            null);
    }
}
