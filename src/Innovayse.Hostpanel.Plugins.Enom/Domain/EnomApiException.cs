using System.Globalization;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// A call to Enom ended without an answer the plugin can act on: the registrar could not be reached, answered something
/// that is not its API, reported a temporary fault or refused in a way the plugin does not recognise. The plugin lets
/// it
/// propagate, and the host treats the operation as unfinished and retries it. The message carries the command, the
/// fault,
/// the HTTP status and Enom's numeric response numbers only: never the request address (it holds the credentials), a
/// parameter or any text Enom sent.
/// </summary>
internal sealed class EnomApiException : Exception
{
    /// <summary>Initializes the exception.</summary>
    /// <param name="fault">Why the call ended without an answer.</param>
    /// <param name="command">The command that was sent.</param>
    /// <param name="httpStatus">
    /// The HTTP status Enom answered, or <see langword="null"/> when it did not answer.
    /// </param>
    /// <param name="responseNumbers">
    /// Enom's numeric response numbers of the refusal, or <see langword="null"/> for none.
    /// </param>
    public EnomApiException(
        EnomApiFault fault,
        EnomCommand command,
        int? httpStatus = null,
        IReadOnlyList<int>? responseNumbers = null)
        : base(Describe(fault, command, httpStatus, responseNumbers))
    {
        Fault = fault;
        Command = command;
        HttpStatus = httpStatus;
        ResponseNumbers = responseNumbers ?? [];
    }

    /// <summary>Gets why the call ended without an answer.</summary>
    public EnomApiFault Fault { get; }

    /// <summary>Gets the command that was sent.</summary>
    public EnomCommand Command { get; }

    /// <summary>Gets the HTTP status Enom answered, or <see langword="null"/> when it did not answer.</summary>
    public int? HttpStatus { get; }

    /// <summary>Gets Enom's numeric response numbers of the refusal; empty when there were none.</summary>
    public IReadOnlyList<int> ResponseNumbers { get; }

    /// <summary>Builds the message from the safe parts only.</summary>
    /// <param name="fault">Why the call ended without an answer.</param>
    /// <param name="command">The command that was sent.</param>
    /// <param name="httpStatus">The HTTP status, or <see langword="null"/>.</param>
    /// <param name="responseNumbers">The response numbers, or <see langword="null"/>.</param>
    /// <returns>The message.</returns>
    private static string Describe(
        EnomApiFault fault,
        EnomCommand command,
        int? httpStatus,
        IReadOnlyList<int>? responseNumbers)
    {
        var message = $"The Enom {command} command ended without a usable answer: {fault}.";
        if (httpStatus is { } status)
        {
            message += $" HTTP status {status.ToString(CultureInfo.InvariantCulture)}.";
        }

        if (responseNumbers is { Count: > 0 })
        {
            var numbers = responseNumbers.Select(number => number.ToString(CultureInfo.InvariantCulture));
            message += $" Response numbers {string.Join(", ", numbers)}.";
        }

        return message;
    }
}
