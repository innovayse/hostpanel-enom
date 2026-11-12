using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Http;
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
/// by one that names only the command and the fault, because the original message can carry request details. The answer
/// is accepted only from the host that was called, is read with a limit on its size and has a fixed time to arrive.
/// The bounded send and read are the SDK's <see cref="PluginHttp"/>; this class only maps its faults to
/// <see cref="EnomApiException"/>.
/// </summary>
internal sealed class EnomTransport
{
    /// <summary>
    /// The most bytes of an answer the transport reads. The largest legitimate answers are lists of domains or records,
    /// far below this; the XML reader caps the characters on top of it.
    /// </summary>
    internal const int MaxResponseBytes = 8 * 1024 * 1024;

    /// <summary>The longest the send of one call may take, and the longest the read of its answer may take.</summary>
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(30);

    /// <summary>The host's transport, which routes every request through its address guard and timeouts.</summary>
    private readonly IPanelTransport _transport;

    /// <summary>
    /// The logger; it is given the command and Enom's numeric codes, never an address or a parameter.
    /// </summary>
    private readonly ILogger _logger;

    /// <summary>The bounded send and read, on the clock the timeout runs on so a test can drive it.</summary>
    private readonly PluginHttp _http;

    /// <summary>Initializes the transport.</summary>
    /// <param name="transport">
    /// The host's transport, which routes every request through its address guard and timeouts.
    /// </param>
    /// <param name="logger">The logger.</param>
    /// <param name="time">The clock the request timeout runs on.</param>
    public EnomTransport(IPanelTransport transport, ILogger logger, TimeProvider time)
    {
        _transport = transport;
        _logger = logger;
        _http = new PluginHttp(time);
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
            using var response = await _http.SendAsync(_transport.CreateClient(), request, RequestTimeout, ct);
            PluginHttp.EnsureFinalHost(response, address);
            if (response.StatusCode != HttpStatusCode.OK)
            {
                throw new EnomApiException(FaultOf(response.StatusCode), command, (int)response.StatusCode);
            }

            var bytes = await _http.ReadBoundedAsync(response, MaxResponseBytes, RequestTimeout, ct);
            await using var body = new MemoryStream(bytes);
            envelope = EnomXmlParser.Parse(body, command);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (PluginHttpException exception)
        {
            throw new EnomApiException(FaultOf(exception.Fault), command);
        }
        catch (EnomApiException)
        {
            throw;
        }
        catch (Exception)
        {
            // Whatever the host's pipeline throws (a handler, a reader) is a failure to get an answer; its own
            // message is never passed on.
            throw new EnomApiException(EnomApiFault.Transport, command);
        }

        return envelope.ErrorCount == 0 ? envelope : envelope with { Failure = Resolve(envelope, command) };
    }

    /// <summary>Tells the fault an HTTP status other than success is: too many calls, Enom failing, or other.</summary>
    /// <param name="status">The HTTP status of the answer.</param>
    /// <returns>The fault.</returns>
    private static EnomApiFault FaultOf(HttpStatusCode status)
    {
        return status switch
        {
            HttpStatusCode.TooManyRequests => EnomApiFault.RateLimited,
            >= HttpStatusCode.InternalServerError => EnomApiFault.ServerError,
            _ => EnomApiFault.HttpStatus,
        };
    }

    /// <summary>Tells the fault a failure of the SDK's HTTP helper is.</summary>
    /// <param name="fault">The fault of the helper.</param>
    /// <returns>The fault.</returns>
    private static EnomApiFault FaultOf(PluginHttpFault fault)
    {
        return fault switch
        {
            PluginHttpFault.TooLarge => EnomApiFault.TooLarge,
            PluginHttpFault.UnexpectedHost => EnomApiFault.RedirectedAway,
            PluginHttpFault.TimedOut => EnomApiFault.Timeout,
            _ => EnomApiFault.Transport,
        };
    }

    /// <summary>
    /// Decides what a refusal means, and throws when it is not a final refusal the plugin recognises. When the answer
    /// carries several response numbers, every one of them must be recognised.
    /// </summary>
    /// <param name="envelope">The answer, which reports at least one error.</param>
    /// <param name="command">The command that was sent.</param>
    /// <returns>The recognised final refusal.</returns>
    /// <exception cref="EnomApiException">
    /// The refusal is a temporary fault or is not one the plugin recognises.
    /// </exception>
    private EnomFailureKind Resolve(EnomEnvelope envelope, EnomCommand command)
    {
        // One answer may carry several numbers. It is a final refusal only when every one of them is recognised: a
        // recognised number beside one the plugin cannot read could hide a refusal of another kind.
        var kinds = envelope.ResponseNumbers
            .Select(value => EnomFailures.Classify(new EnomResponseNumber(value)))
            .ToList();
        if (kinds is [{ } first, ..] && kinds.All(kind => kind is not null))
        {
            _logger.LogInformation(
                "Enom {Command} was refused as {Kind}, response numbers {ResponseNumbers}.",
                command,
                first,
                string.Join(", ", envelope.ResponseNumbers));
            return first;
        }

        if (kinds.Count == 0 && envelope.RrpCode is { } rrp && EnomFailures.Classify(rrp) is { } rrpKind)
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
