using System.Net;
using Hostpanel.Sdk.Plugins.Provisioning;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>
/// Sends a command to Enom and returns the answer, or throws when there is no answer the plugin can act on. The
/// credentials travel in the body of a POST request, never in the address, so the address holds nothing secret and a
/// log of the host's HTTP client cannot reveal them. An exception from the client or the pipeline behind it is replaced
/// by one that names only the command and the fault, because the original message can carry request details.
/// </summary>
internal sealed class EnomTransport
{
    /// <summary>The host's transport, which routes every request through its address guard and timeouts.</summary>
    private readonly IPanelTransport _transport;

    /// <summary>
    /// The logger; it is given the command and Enom's numeric codes, never an address or a parameter.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>Initializes the transport.</summary>
    /// <param name="transport">
    /// The host's transport, which routes every request through its address guard and timeouts.
    /// </param>
    /// <param name="logger">The logger.</param>
    public EnomTransport(IPanelTransport transport, ILogger logger)
    {
        _transport = transport;
        _logger = logger;
    }

    /// <summary>Sends a command.</summary>
    /// <param name="account">The reseller account the command runs for.</param>
    /// <param name="command">The command.</param>
    /// <param name="query">The parameters of the command, without the credentials.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>
    /// The answer, with <see cref="EnomEnvelope.Failure"/> set when Enom refused for a recognised final reason.
    /// </returns>
    /// <exception cref="EnomApiException">
    /// Enom could not be reached, answered something that is not its API, reported a temporary fault or refused for a
    /// reason the plugin does not recognise.
    /// </exception>
    /// <exception cref="OperationCanceledException">The caller cancelled.</exception>
    public async Task<EnomEnvelope> SendAsync(
        EnomAccount account,
        EnomCommand command,
        EnomQuery query,
        CancellationToken ct)
    {
        var full = new EnomQuery()
            .Add(EnomParameters.Command, EnomWireNames.Command(command))
            .Add(EnomParameters.Uid, account.Uid)
            .Add(EnomParameters.Pw, account.Token)
            .Add(EnomParameters.ResponseType, EnomParameters.Xml)
            .AddAll(query);
        var address = new Uri(EnomEndpoints.For(account.Environment));

        EnomEnvelope envelope;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, address) { Content = full.ToFormContent() };
            using var response = await _transport.CreateClient().SendAsync(request, ct);
            if (response.StatusCode != HttpStatusCode.OK)
            {
                throw new EnomApiException(EnomApiFault.HttpStatus, command, (int)response.StatusCode);
            }

            await using var body = await response.Content.ReadAsStreamAsync(ct);
            envelope = EnomXmlParser.Parse(body, command);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw new EnomApiException(EnomApiFault.Timeout, command);
        }
        catch (EnomApiException)
        {
            throw;
        }
        catch (Exception)
        {
            // Whatever the host's pipeline throws (a refused address, a handler, a reader) is a failure to get an
            // answer; its own message is never passed on.
            throw new EnomApiException(EnomApiFault.Transport, command);
        }

        return envelope.ErrorCount == 0 ? envelope : envelope with { Failure = Resolve(envelope, command) };
    }

    /// <summary>
    /// Decides what a refusal means, and throws when it is not a final refusal the plugin recognises.
    /// </summary>
    /// <param name="envelope">The answer, which reports at least one error.</param>
    /// <param name="command">The command that was sent.</param>
    /// <returns>The recognised final refusal.</returns>
    /// <exception cref="EnomApiException">
    /// The refusal is a temporary fault or is not one the plugin recognises.
    /// </exception>
    private EnomFailureKind Resolve(EnomEnvelope envelope, EnomCommand command)
    {
        foreach (var value in envelope.ResponseNumbers)
        {
            if (EnomFailures.Classify(new EnomResponseNumber(value)) is { } kind)
            {
                _logger.LogInformation(
                    "Enom {Command} was refused as {Kind}, response numbers {ResponseNumbers}.",
                    command,
                    kind,
                    string.Join(", ", envelope.ResponseNumbers));
                return kind;
            }
        }

        if (envelope.RrpCode is { } rrp && EnomFailures.Classify(rrp) is { } rrpKind)
        {
            _logger.LogInformation(
                "Enom {Command} was refused as {Kind}, registry code {RrpCode}.",
                command,
                rrpKind,
                rrp);
            return rrpKind;
        }

        var transient = envelope.ResponseNumbers.Any(value => EnomFailures.IsTransient(new EnomResponseNumber(value)))
            || (envelope.RrpCode is { } code && EnomFailures.IsTransient(code));
        _logger.LogWarning(
            "Enom {Command} was refused in a way the plugin does not recognise, "
            + "response numbers {ResponseNumbers}, registry code {RrpCode}.",
            command,
            string.Join(", ", envelope.ResponseNumbers),
            envelope.RrpCode);
        throw new EnomApiException(
            transient ? EnomApiFault.Transient : EnomApiFault.Unclassified,
            command,
            null,
            envelope.ResponseNumbers);
    }
}
