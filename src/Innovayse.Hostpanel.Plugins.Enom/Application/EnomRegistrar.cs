using Hostpanel.Sdk.Base;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Lifecycle;
using Hostpanel.Sdk.Plugins.Provisioning;
using Hostpanel.Sdk.Plugins.Registrar;
using Hostpanel.Sdk.Plugins.Results;
using Innovayse.Hostpanel.Plugins.Enom.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Innovayse.Hostpanel.Plugins.Enom.Application;

/// <summary>
/// The Enom registrar plugin: it registers, transfers and renews domains at Enom, keeps their nameservers, contacts and
/// switches, manages the DNS records and the e-mail forwarding Enom hosts, lists the domains of the account for an import and reads
/// the price list of the account. It does not read the authorization code, because Enom mails it instead of revealing it, so that answers not supported.
/// One plugin serves one Enom reseller account, which arrives in every call, so the plugin keeps no state between
/// calls. It implements <see cref="IPluginStatus"/>, so the Integrations page shows the result of the connection test
/// for the saved settings, and says so when they point at the test environment.
/// </summary>
public sealed class EnomRegistrar
    : RegistrarProviderBase, IRegistrarOperationsPlugin, IRegistrarEmailForwardingPlugin, IRegistrarDomainListPlugin, IPluginStatus
{
    /// <summary>The plugin id as declared in plugin.json.</summary>
    public const string PluginId = "enom";

    /// <summary>The operations on a domain as a whole.</summary>
    private readonly EnomDomainOperations _domains;

    /// <summary>The transfers.</summary>
    private readonly EnomTransferOperations _transfers;

    /// <summary>The nameservers.</summary>
    private readonly EnomNameserverOperations _nameservers;

    /// <summary>The DNS records.</summary>
    private readonly EnomHostOperations _hosts;

    /// <summary>The registrant contact.</summary>
    private readonly EnomContactOperations _contacts;

    /// <summary>The privacy service.</summary>
    private readonly EnomPrivacyOperations _privacy;

    /// <summary>The e-mail forwarding.</summary>
    private readonly EnomForwardingOperations _forwarding;

    /// <summary>The price list.</summary>
    private readonly EnomPricingOperations _pricing;

    /// <summary>The list of the domains of the account.</summary>
    private readonly EnomPortfolioOperations _portfolio;

    /// <summary>Initializes the plugin; called by the plugin activator through this constructor.</summary>
    /// <param name="transport">The host's transport: the only way the plugin reaches the network.</param>
    /// <param name="configuration">Composed configuration of the host.</param>
    /// <param name="logger">Structured logger.</param>
    public EnomRegistrar(IPanelTransport transport, IConfiguration configuration, ILogger<EnomRegistrar> logger)
        : this(transport, configuration, logger, TimeProvider.System)
    {
    }

    /// <summary>Initializes the plugin with the clock its request timeouts run on; tests drive that clock.</summary>
    /// <param name="transport">The host's transport: the only way the plugin reaches the network.</param>
    /// <param name="configuration">Composed configuration of the host.</param>
    /// <param name="logger">Structured logger.</param>
    /// <param name="time">The clock the request timeout of every call runs on.</param>
    internal EnomRegistrar(
        IPanelTransport transport,
        IConfiguration configuration,
        ILogger<EnomRegistrar> logger,
        TimeProvider time)
        : base(PluginId, configuration, logger)
    {
        var enom = new EnomTransport(transport, logger, time);
        var domainClient = new EnomDomainClient(enom);
        var nameserverClient = new EnomNameserverClient(enom);
        var contactClient = new EnomContactClient(enom);
        var serviceClient = new EnomServiceClient(enom);
        _privacy = new EnomPrivacyOperations(contactClient, serviceClient);
        _domains = new EnomDomainOperations(domainClient, _privacy);
        _transfers = new EnomTransferOperations(domainClient, new EnomTransferClient(enom));
        _nameservers = new EnomNameserverOperations(nameserverClient);
        _hosts = new EnomHostOperations(nameserverClient, new EnomHostClient(enom));
        _contacts = new EnomContactOperations(contactClient);
        _forwarding = new EnomForwardingOperations(nameserverClient, new EnomForwardingClient(enom), serviceClient);
        _pricing = new EnomPricingOperations(new EnomPricingClient(enom));
        _portfolio = new EnomPortfolioOperations(new EnomPortfolioClient(enom));
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarAvailability, RegistrarRefusalReason>> CheckAvailabilityAsync(
        RegistrarAvailabilityContext context,
        CancellationToken ct)
    {
        return _domains.CheckAvailabilityAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RegisterAsync(
        RegistrarRegisterContext context,
        CancellationToken ct)
    {
        return _domains.RegisterAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> TransferAsync(
        RegistrarTransferContext context,
        CancellationToken ct)
    {
        return _transfers.TransferAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> RenewAsync(
        RegistrarRenewContext context,
        CancellationToken ct)
    {
        return _domains.RenewAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarOrder, RegistrarRefusalReason>> CheckDomainActiveAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _transfers.CheckDomainActiveAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> CancelTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _transfers.CancelTransferAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> InitiateOutgoingTransferAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _transfers.InitiateOutgoingTransferAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarEppCode, RegistrarRefusalReason>> GetEppCodeAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return Task.FromResult(ValueResult<RegistrarEppCode, RegistrarRefusalReason>.NotSupported());
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetNameserversAsync(
        RegistrarNameserversContext context,
        CancellationToken ct)
    {
        return _nameservers.SetNameserversAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetAutoRenewAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _domains.SetAutoRenewAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetWhoisPrivacyAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _privacy.SetAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetRegistrarLockAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _domains.SetRegistrarLockAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarContact, RegistrarRefusalReason>> GetContactAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _contacts.GetContactAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetContactAsync(
        RegistrarContactContext context,
        CancellationToken ct)
    {
        return _contacts.SetContactAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<RegistrarDnsRecord>, RegistrarRefusalReason>> GetDnsRecordsAsync(
        RegistrarDomainContext context,
        CancellationToken ct)
    {
        return _hosts.GetDnsRecordsAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> AddDnsRecordAsync(
        RegistrarDnsRecordContext context,
        CancellationToken ct)
    {
        return _hosts.AddDnsRecordAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> UpdateDnsRecordAsync(
        RegistrarDnsRecordUpdateContext context,
        CancellationToken ct)
    {
        return _hosts.UpdateDnsRecordAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> DeleteDnsRecordAsync(
        RegistrarDnsRecordRemovalContext context,
        CancellationToken ct)
    {
        return _hosts.DeleteDnsRecordAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<IReadOnlyList<RegistrarTldPricing>, RegistrarRefusalReason>> GetTldPricingAsync(
        RegistrarPricingContext context,
        CancellationToken ct)
    {
        return _pricing.GetTldPricingAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<ValueResult<RegistrarDomainPage, RegistrarRefusalReason>> ListDomainsAsync(
        RegistrarDomainListContext context,
        CancellationToken ct)
    {
        return _portfolio.ListDomainsAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<PanelConnectionTestResult> TestConnectionAsync(
        RegistrarTestConnectionContext context,
        CancellationToken ct)
    {
        return _domains.TestConnectionAsync(context, ct);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Reads the saved settings (the status check has no connection to take them from) and runs the connection test with
    /// them. The detail never carries the account id, the token or a word Enom wrote.
    /// </remarks>
    public async Task<PluginStatusReport> GetStatusAsync(CancellationToken ct)
    {
        var testMode = bool.TryParse(GetConfig(EnomConfigKeys.TestMode), out var saved)
            ? saved
            : EnomConfigKeys.TestModeDefault;
        var connection = new RegistrarConnection(
            GetConfig(EnomConfigKeys.AccountId),
            GetConfig(EnomConfigKeys.ApiKey),
            null,
            null,
            testMode);
        var test = await TestConnectionAsync(new RegistrarTestConnectionContext(connection), ct);
        return EnomStatusReports.From(test, testMode);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> SetEmailForwardingAsync(
        RegistrarFlagContext context,
        CancellationToken ct)
    {
        return _forwarding.SetEmailForwardingAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> AddEmailForwardingRuleAsync(
        RegistrarEmailForwardingRuleContext context,
        CancellationToken ct)
    {
        return _forwarding.AddEmailForwardingRuleAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> UpdateEmailForwardingRuleAsync(
        RegistrarEmailForwardingRuleContext context,
        CancellationToken ct)
    {
        return _forwarding.UpdateEmailForwardingRuleAsync(context, ct);
    }

    /// <inheritdoc/>
    public Task<OperationResult<RegistrarRefusalReason>> DeleteEmailForwardingRuleAsync(
        RegistrarEmailForwardingRemovalContext context,
        CancellationToken ct)
    {
        return _forwarding.DeleteEmailForwardingRuleAsync(context, ct);
    }
}
