using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure;

/// <summary>
/// The words Enom uses for the closed sets of the plugin, in one place: the command names, the service names, the host
/// record types and the order statuses.
/// </summary>
internal static class EnomWireNames
{
    /// <summary>The status text of a completed order.</summary>
    private const string OrderCompleted = "Success";

    /// <summary>The status text of an order that waits for the registrant's consent.</summary>
    private const string OrderPending = "Order Pending";

    /// <summary>Gives the name Enom knows a command by.</summary>
    /// <param name="command">The command.</param>
    /// <returns>The command name.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="command"/> is not a defined command.</exception>
    public static string Command(EnomCommand command)
    {
        return command switch
        {
            EnomCommand.Check => "Check",
            EnomCommand.GetDomainInfo => "GetDomainInfo",
            EnomCommand.Purchase => "Purchase",
            EnomCommand.Extend => "Extend",
            EnomCommand.GetDns => "GetDNS",
            EnomCommand.ModifyNs => "ModifyNS",
            EnomCommand.GetRegLock => "GetRegLock",
            EnomCommand.SetRegLock => "SetRegLock",
            EnomCommand.GetRenew => "GetRenew",
            EnomCommand.SetRenew => "SetRenew",
            EnomCommand.GetContacts => "GetContacts",
            EnomCommand.Contacts => "Contacts",
            EnomCommand.GetWhoisContact => "GetWhoisContact",
            EnomCommand.GetBalance => "GetBalance",
            EnomCommand.PurchaseServices => "PurchaseServices",
            EnomCommand.EnableServices => "EnableServices",
            EnomCommand.DisableServices => "DisableServices",
            EnomCommand.GetHosts => "GetHosts",
            EnomCommand.SetHosts => "SetHosts",
            EnomCommand.GetForwarding => "GetForwarding",
            EnomCommand.Forwarding => "Forwarding",
            EnomCommand.TpCreateOrder => "TP_CreateOrder",
            EnomCommand.TpGetOrdersByDomain => "TP_GetOrdersByDomain",
            EnomCommand.TpCancelOrder => "TP_CancelOrder",
            EnomCommand.SynchAuthInfo => "SynchAuthInfo",
            _ => throw new ArgumentOutOfRangeException(nameof(command), command, "Not an Enom command."),
        };
    }

    /// <summary>Gives the name Enom knows a service by.</summary>
    /// <param name="service">The service.</param>
    /// <returns>The service name.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="service"/> is not a defined service.</exception>
    public static string Service(EnomService service)
    {
        return service switch
        {
            EnomService.WhoisPrivacy => "WPPS",
            EnomService.EmailForwarding => "EmailForwarding",
            _ => throw new ArgumentOutOfRangeException(nameof(service), service, "Not an Enom service."),
        };
    }

    /// <summary>Gives the name Enom knows a host record type by.</summary>
    /// <param name="type">The type.</param>
    /// <returns>The type name.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="type"/> is not a defined type.</exception>
    public static string HostType(EnomHostType type)
    {
        return type switch
        {
            EnomHostType.A => "A",
            EnomHostType.Aaaa => "AAAA",
            EnomHostType.Cname => "CNAME",
            EnomHostType.Mx => "MX",
            EnomHostType.Mxe => "MXE",
            EnomHostType.Txt => "TXT",
            EnomHostType.Url => "URL",
            EnomHostType.Frame => "FRAME",
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Not an Enom host record type."),
        };
    }

    /// <summary>Reads a host record type.</summary>
    /// <param name="text">The text Enom sent.</param>
    /// <param name="type">The type, set when this returns <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when the text names a type of the closed set.</returns>
    public static bool TryHostType(string? text, out EnomHostType type)
    {
        foreach (var candidate in Enum.GetValues<EnomHostType>())
        {
            if (string.Equals(HostType(candidate), text?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                type = candidate;
                return true;
            }
        }

        type = default;
        return false;
    }

    /// <summary>Reads the status of an order.</summary>
    /// <param name="text">The text Enom sent.</param>
    /// <param name="status">The status, set when this returns <see langword="true"/>.</param>
    /// <returns><see langword="true"/> when the text names a status of the closed set.</returns>
    public static bool TryOrderStatus(string? text, out EnomOrderStatus status)
    {
        status = default;
        if (string.Equals(text?.Trim(), OrderCompleted, StringComparison.OrdinalIgnoreCase))
        {
            status = EnomOrderStatus.Completed;
            return true;
        }

        if (string.Equals(text?.Trim(), OrderPending, StringComparison.OrdinalIgnoreCase))
        {
            status = EnomOrderStatus.Pending;
            return true;
        }

        return false;
    }
}
