using Innovayse.Hostpanel.Plugins.Enom.Application.Interfaces;
using Innovayse.Hostpanel.Plugins.Enom.Domain;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;
using Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>Talks to Enom about a domain as a whole, and turns the answers into the plugin's own types.</summary>
internal sealed class EnomDomainClient : IEnomDomainApi
{
    /// <summary>The value of the required element of an extended attribute that must always be given.</summary>
    private const long RequiredAttribute = 1;

    /// <summary>Sends the commands.</summary>
    private readonly EnomTransport _transport;

    /// <summary>Initializes the client.</summary>
    /// <param name="transport">Sends the commands.</param>
    public EnomDomainClient(EnomTransport transport)
    {
        _transport = transport;
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<EnomAvailability>> CheckAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct)
    {
        var query = EnomQueries.For(name)
            .Add(EnomParameters.Version, EnomParameters.CheckVersion)
            .AddFlag(EnomParameters.IncludeProperties, true);
        var envelope = await _transport.SendAsync(account, EnomCommand.Check, query, ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer<EnomAvailability>.Failed(kind);
        }

        var domain = envelope.Body.RequiredSection(EnomElements.Domains, EnomElements.Domain);
        var premium = (domain.Flag(EnomElements.IsPremium) ?? false)
            || (domain.Flag(EnomElements.IsPlatinum) ?? false)
            || (domain.Flag(EnomElements.IsEap) ?? false);
        var status = domain.RequiredNumber(EnomElements.RrpCode) switch
        {
            EnomRrpCodes.NameAvailable => premium ? EnomNameStatus.NotOffered : EnomNameStatus.Available,
            EnomRrpCodes.NameNotAvailable => EnomNameStatus.Registered,
            _ => throw new EnomApiException(EnomApiFault.UnknownValue, EnomCommand.Check),
        };

        var properties = domain.Section(EnomElements.Properties);
        return EnomAnswer<EnomAvailability>.Ok(new EnomAvailability(
            status,
            properties?.Flag(EnomElements.AllowWpps) ?? false,
            properties?.Integer(EnomElements.MinRegYear) ?? EnomLimits.MinYears,
            properties?.Integer(EnomElements.MaxRegYear) ?? EnomLimits.MaxYears));
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<EnomDomainInfo>> GetInfoAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct)
    {
        var envelope = await _transport.SendAsync(account, EnomCommand.GetDomainInfo, EnomQueries.For(name), ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer<EnomDomainInfo>.Failed(kind);
        }

        var status = envelope.Body.RequiredSection(EnomElements.GetDomainInfo, EnomElements.Status);
        var registration = status.RequiredText(EnomElements.RegistrationStatus);
        if (!string.Equals(registration, EnomElements.RegisteredStatus, StringComparison.OrdinalIgnoreCase))
        {
            throw new EnomApiException(EnomApiFault.UnknownValue, EnomCommand.GetDomainInfo);
        }

        return EnomAnswer<EnomDomainInfo>.Ok(new EnomDomainInfo(status.RequiredDate(EnomElements.Expiration)));
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<EnomRegistrationState>> GetRegistrationAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct)
    {
        var command = EnomCommand.GetRegistrationStatus;
        var envelope = await _transport.SendAsync(account, command, EnomQueries.For(name), ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer<EnomRegistrationState>.Failed(kind);
        }

        return EnomWireNames.TryRegistrationStatus(envelope.Body.Text(EnomElements.RegistrationStatus), out var status)
            ? EnomAnswer<EnomRegistrationState>.Ok(new EnomRegistrationState(status))
            : throw new EnomApiException(EnomApiFault.UnknownValue, command);
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<EnomOrder>> PurchaseAsync(
        EnomAccount account,
        EnomPurchase purchase,
        CancellationToken ct)
    {
        var query = EnomQueries.For(purchase.Name)
            .Add(EnomParameters.NumYears, purchase.Years)
            .AddFlag(EnomParameters.AllowQueuing, false)
            .AddFlag(EnomParameters.UnlockRegistrar, false)
            .AddFlag(EnomParameters.RenewName, purchase.AutoRenew)
            .AddContact(EnomParameters.RegistrantPrefix, purchase.Registrant)
            .AddRoles(purchase.Roles)
            .AddExtendedAttributes(purchase.ExtendedAttributes);
        if (purchase.Nameservers.Count == 0)
        {
            query.Add(EnomParameters.UseDns, EnomParameters.DefaultDns);
        }

        for (var index = 0; index < purchase.Nameservers.Count; index++)
        {
            query.Add(
                EnomQueries.Numbered(EnomParameters.NameserverPrefix, EnomParameters.FirstIndex + index),
                purchase.Nameservers[index]);
        }

        var envelope = await _transport.SendAsync(account, EnomCommand.Purchase, query, ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer<EnomOrder>.Failed(kind);
        }

        // Anything but a real time success, a queued order included, is not an order the plugin can follow.
        if (envelope.RrpCode != EnomRrpCodes.Success
            || !EnomWireNames.TryOrderStatus(envelope.Body.Text(EnomElements.OrderStatus), out var status))
        {
            throw new EnomApiException(EnomApiFault.UnknownValue, EnomCommand.Purchase);
        }

        return EnomAnswer<EnomOrder>.Ok(
            new EnomOrder(status, envelope.Body.Section(EnomElements.DomainInfo)?.Date(EnomElements.RegistryExpDate)));
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<EnomExtension>> ExtendAsync(
        EnomAccount account,
        EnomDomainName name,
        int years,
        CancellationToken ct)
    {
        var query = EnomQueries.For(name).Add(EnomParameters.NumYears, years);
        var envelope = await _transport.SendAsync(account, EnomCommand.Extend, query, ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer<EnomExtension>.Failed(kind);
        }

        if (envelope.RrpCode != EnomRrpCodes.Success)
        {
            throw new EnomApiException(EnomApiFault.UnknownValue, EnomCommand.Extend);
        }

        return EnomAnswer<EnomExtension>.Ok(
            new EnomExtension(envelope.Body.Section(EnomElements.DomainInfo)?.Date(EnomElements.RegistryExpDate)));
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<IReadOnlyList<EnomExtendedAttribute>>> GetExtendedAttributesAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct)
    {
        var query = new EnomQuery().Add(EnomParameters.Tld, name.Tld);
        var envelope = await _transport.SendAsync(account, EnomCommand.GetExtAttributes, query, ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer<IReadOnlyList<EnomExtendedAttribute>>.Failed(kind);
        }

        var attributes = new List<EnomExtendedAttribute>();
        if (envelope.Body.Section(EnomElements.Attributes) is { } section)
        {
            foreach (var attribute in section.Sections(EnomElements.Attribute))
            {
                var options = attribute.Section(EnomElements.AttributeOptions)?.Sections(EnomElements.AttributeOption)
                    .Select(option => option.RequiredText(EnomElements.AttributeOptionValue))
                    .ToList() ?? [];
                attributes.Add(new EnomExtendedAttribute(
                    attribute.RequiredText(EnomElements.AttributeName),
                    attribute.Number(EnomElements.AttributeRequired) == RequiredAttribute,
                    options));
            }
        }

        return EnomAnswer<IReadOnlyList<EnomExtendedAttribute>>.Ok(attributes);
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<EnomFlag>> GetRegistrarLockAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct)
    {
        var envelope = await _transport.SendAsync(account, EnomCommand.GetRegLock, EnomQueries.For(name), ct);
        return envelope.Failure is { } kind
            ? EnomAnswer<EnomFlag>.Failed(kind)
            : EnomAnswer<EnomFlag>.Ok(new EnomFlag(envelope.Body.RequiredFlag(EnomElements.RegLock)));
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer> SetRegistrarLockAsync(
        EnomAccount account,
        EnomDomainName name,
        bool locked,
        CancellationToken ct)
    {
        // Enom words the parameter the other way round: it says whether the domain is unlocked.
        var query = EnomQueries.For(name).AddFlag(EnomParameters.UnlockRegistrar, !locked);
        var envelope = await _transport.SendAsync(account, EnomCommand.SetRegLock, query, ct);
        return envelope.Failure is { } kind ? EnomAnswer.Failed(kind) : EnomAnswer.Ok();
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<EnomFlag>> GetAutoRenewAsync(
        EnomAccount account,
        EnomDomainName name,
        CancellationToken ct)
    {
        var envelope = await _transport.SendAsync(account, EnomCommand.GetRenew, EnomQueries.For(name), ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer<EnomFlag>.Failed(kind);
        }

        // Enom's documentation names the flag two ways; the answer that is shown writes it as the first.
        var enabled = envelope.Body.Flag(EnomElements.AutoRenew) ?? envelope.Body.RequiredFlag(EnomElements.RenewName);
        return EnomAnswer<EnomFlag>.Ok(new EnomFlag(enabled));
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer> SetAutoRenewAsync(
        EnomAccount account,
        EnomDomainName name,
        bool enabled,
        CancellationToken ct)
    {
        var query = EnomQueries.For(name).AddFlag(EnomParameters.RenewFlag, enabled);
        var envelope = await _transport.SendAsync(account, EnomCommand.SetRenew, query, ct);
        return envelope.Failure is { } kind ? EnomAnswer.Failed(kind) : EnomAnswer.Ok();
    }

    /// <inheritdoc/>
    public async Task<EnomAnswer<EnomBalance>> GetBalanceAsync(EnomAccount account, CancellationToken ct)
    {
        var envelope = await _transport.SendAsync(account, EnomCommand.GetBalance, new EnomQuery(), ct);
        if (envelope.Failure is { } kind)
        {
            return EnomAnswer<EnomBalance>.Failed(kind);
        }

        var count = envelope.Body.Integer(EnomElements.DomainCount)
            ?? throw new EnomApiException(EnomApiFault.Malformed, EnomCommand.GetBalance);
        return EnomAnswer<EnomBalance>.Ok(new EnomBalance(count));
    }
}
