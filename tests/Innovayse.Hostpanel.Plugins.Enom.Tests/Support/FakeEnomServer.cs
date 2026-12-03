using System.Globalization;
using System.Net;
using System.Text;
using System.Web;
using Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

/// <summary>
/// The fake Enom: a small stateful reseller account behind the HTTP boundary. It answers the commands the plugin sends
/// the way Enom's documentation shows them, keeps the domains, transfer orders and settings the commands change, and
/// records every request. Tests arrange the account through <see cref="Domains"/> and <see cref="TransferOrders"/> and
/// can force any answer through <see cref="Intercept"/>.
/// </summary>
internal sealed class FakeEnomServer : HttpMessageHandler
{
    /// <summary>The account id the fake accepts.</summary>
    public const string Uid = "reseller-id-4711";

    /// <summary>The API token the fake accepts.</summary>
    public const string Token = "token-secret-4711";

    /// <summary>A response number for a domain the account does not hold: validation, not found, domain name.</summary>
    public const int NotHeld = 316153;

    /// <summary>
    /// A response number for credentials the fake does not accept: authentication, unauthorized, login id.
    /// </summary>
    public const int BadLogin = 413155;

    /// <summary>A response number for a domain name that already exists: validation, duplicate, domain name.</summary>
    public const int Taken = 302153;

    /// <summary>A response number for a reseller balance that is too low: payment, insufficient balance.</summary>
    public const int NoFunds = 524181;

    /// <summary>
    /// A response number for a rejected authorization code: validation, invalid, authorization answer.
    /// </summary>
    public const int BadAuthorization = 304185;

    /// <summary>A response number for a policy refusal: policy, does not apply, no parameter.</summary>
    public const int PolicyRefusal = 700000;

    /// <summary>A response number for a fault of Enom: system, does not apply, no parameter.</summary>
    public const int SystemFault = 600000;

    /// <summary>The moment the fake registers a domain at; registrations run for whole years from it.</summary>
    public static readonly DateTimeOffset RegisteredAt = new(2026, 1, 1, 9, 30, 0, TimeSpan.Zero);

    /// <summary>The expiry text shape Enom writes in a domain information answer.</summary>
    private const string ExpiryShape = "M/d/yyyy h:mm:ss tt";

    /// <summary>The shape of a registry date in an order answer.</summary>
    private const string RegistryShape = "yyyy-MM-dd HH:mm:ss.fff";

    /// <summary>The prefix of the registrant parameters of a request.</summary>
    private const string RegistrantPrefix = "registrant";

    /// <summary>The transfer order number the fake gives the first order.</summary>
    private const long FirstOrderId = 5000;

    /// <summary>Gets the domains of the account, by name.</summary>
    public Dictionary<string, FakeEnomDomain> Domains { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets the names registered by someone else, which the account cannot register.</summary>
    public HashSet<string> TakenNames { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the names the account has an unfinished registration for, which Enom reports as processing.
    /// </summary>
    public HashSet<string> PendingRegistrations { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets the transfer orders of the account.</summary>
    public List<FakeEnomTransferOrder> TransferOrders { get; } = [];

    /// <summary>Gets the extended attributes Enom lists for a top level domain, by the top level domain.</summary>
    public Dictionary<string, List<FakeEnomExtendedAttribute>> ExtendedAttributes { get; } = new(
        StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets the entries of the price list of the account.</summary>
    public List<FakeEnomPrice> Prices { get; } = [];

    /// <summary>Gets every request received, in order.</summary>
    public List<RecordedRequest> Requests { get; } = [];

    /// <summary>
    /// Gets or sets a hook that may answer a command with a ready made reply instead of the fake's own; it returns
    /// <see langword="null"/> to leave the command to the fake.
    /// </summary>
    public Func<RecordedRequest, FakeReply?>? Intercept { get; set; }

    /// <summary>Gets or sets a value indicating whether the reseller balance is too low for a purchase.</summary>
    public bool OutOfFunds { get; set; }

    /// <summary>Counts the requests received for a command.</summary>
    /// <param name="command">The command name.</param>
    /// <returns>How many requests came.</returns>
    public int Count(string command)
    {
        return Requests.Count(request => string.Equals(request.Command, command, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Builds the answer of a command that worked.</summary>
    /// <param name="inner">The elements of the answer, without the closing ones.</param>
    /// <returns>The XML document.</returns>
    public static string Ok(string inner)
    {
        return "<?xml version=\"1.0\" encoding=\"utf-8\"?><interface-response>"
            + inner
            + "<ErrCount>0</ErrCount><Done>true</Done></interface-response>";
    }

    /// <summary>
    /// Builds the answer of a command Enom refused. The text echoes a value the caller sent, as Enom's does.
    /// </summary>
    /// <param name="numbers">The six digit response numbers, one for each error of the answer.</param>
    /// <returns>The XML document.</returns>
    public static string Fail(params int[] numbers)
    {
        const string echoed = "the-caller-text-sld.test";
        var errors = string.Concat(numbers.Select((_, index) => $"<Err{index + 1}>Refused: {echoed}</Err{index + 1}>"));
        var responses = string.Concat(numbers.Select(
            number => $"<response><ResponseNumber>{number}</ResponseNumber>"
                + $"<ResponseString>{echoed}</ResponseString></response>"));
        return "<?xml version=\"1.0\" encoding=\"utf-8\"?><interface-response>"
            + $"<errors>{errors}</errors><ResponseCount>{numbers.Length}</ResponseCount>"
            + $"<responses>{responses}</responses>"
            + $"<ErrCount>{numbers.Length}</ErrCount><Done>true</Done></interface-response>";
    }

    /// <summary>Adds a domain the account holds, expiring a year after the registration moment.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The domain, for further arrangement.</returns>
    public FakeEnomDomain Hold(string name)
    {
        var domain = new FakeEnomDomain { Expires = RegisteredAt.AddYears(1) };
        Domains[name] = domain;
        return domain;
    }

    /// <summary>Answers a request from the account's state and records it.</summary>
    /// <param name="request">The request.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The reply.</returns>
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var uri = request.RequestUri ?? throw new InvalidOperationException("The request has no address.");
        var form = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        var query = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var source in new[] { HttpUtility.ParseQueryString(uri.Query), HttpUtility.ParseQueryString(form) })
        {
            foreach (var key in source.AllKeys.OfType<string>())
            {
                query[key] = source[key] ?? string.Empty;
            }
        }

        var command = query.GetValueOrDefault("command") ?? string.Empty;
        var recorded = new RecordedRequest(request.Method, uri, command, query);
        Requests.Add(recorded);

        var reply = Intercept?.Invoke(recorded) ?? new FakeReply(HttpStatusCode.OK, Answer(recorded));
        var content = new StringContent(reply.Body, Encoding.UTF8, "text/xml");
        return new HttpResponseMessage(reply.Status) { Content = content, RequestMessage = request };
    }

    /// <summary>Builds one XML element.</summary>
    /// <param name="name">The element name.</param>
    /// <param name="value">The text of the element, written as it is.</param>
    /// <returns>The element.</returns>
    private static string El(string name, object value)
    {
        return $"<{name}>{value}</{name}>";
    }

    /// <summary>Formats a date the way an order answer writes it.</summary>
    /// <param name="moment">The moment.</param>
    /// <returns>The text.</returns>
    private static string Registry(DateTimeOffset moment)
    {
        return moment.ToString(RegistryShape, CultureInfo.InvariantCulture);
    }

    /// <summary>Formats a date the way a domain information answer writes it.</summary>
    /// <param name="moment">The moment.</param>
    /// <returns>The text.</returns>
    private static string Expiry(DateTimeOffset moment)
    {
        return moment.ToString(ExpiryShape, CultureInfo.InvariantCulture);
    }

    /// <summary>Lists the values of the numbered nameserver parameters of a request, in order.</summary>
    /// <param name="query">The query parameters.</param>
    /// <returns>The nameservers.</returns>
    private static List<string> NameserversOf(IReadOnlyDictionary<string, string> query)
    {
        return query
            .Where(pair => pair.Key.StartsWith("ns", StringComparison.OrdinalIgnoreCase))
            .OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .Select(pair => pair.Value)
            .ToList();
    }

    /// <summary>Keeps the registrant fields a command sent.</summary>
    /// <param name="domain">The domain.</param>
    /// <param name="query">The query parameters.</param>
    private static void StoreRegistrant(FakeEnomDomain domain, IReadOnlyDictionary<string, string> query)
    {
        var fields = query.Where(pair => pair.Key.StartsWith(RegistrantPrefix, StringComparison.OrdinalIgnoreCase));
        foreach (var pair in fields)
        {
            domain.Registrant[pair.Key[RegistrantPrefix.Length..]] = pair.Value;
        }
    }

    /// <summary>Answers the contacts of a domain.</summary>
    /// <param name="domain">The domain.</param>
    /// <returns>The XML document.</returns>
    private static string GetContacts(FakeEnomDomain domain)
    {
        var fields = domain.Registrant
            .Select(pair => El("Registrant" + pair.Key, HttpUtility.HtmlEncode(pair.Value)));
        var registrant = domain.Registrant.Count == 0 ? string.Empty : El("Registrant", string.Concat(fields));
        return Ok(El(
            "GetContacts",
            registrant
            + El("WPPSAllowed", domain.PrivacyAllowed ? 1 : 0)
            + El("WPPSExists", domain.PrivacyExists ? 1 : 0)
            + El("WPPSEnabled", domain.PrivacyEnabled ? 1 : 0)));
    }

    /// <summary>Applies a nameserver change.</summary>
    /// <param name="domain">The domain.</param>
    /// <param name="query">The query parameters.</param>
    private static void ModifyNameservers(FakeEnomDomain domain, IReadOnlyDictionary<string, string> query)
    {
        domain.UsesEnomDns = false;
        domain.Nameservers = NameserversOf(query);
    }

    /// <summary>Replaces the host records of a domain.</summary>
    /// <param name="domain">The domain.</param>
    /// <param name="query">The query parameters.</param>
    private static void SetHosts(FakeEnomDomain domain, IReadOnlyDictionary<string, string> query)
    {
        domain.Hosts.Clear();
        for (var index = 1; query.ContainsKey($"hostname{index}"); index++)
        {
            int? preference = query.TryGetValue($"mxpref{index}", out var text)
                ? int.Parse(text, CultureInfo.InvariantCulture)
                : null;
            domain.Hosts.Add(
                (query[$"recordtype{index}"], query[$"hostname{index}"], query[$"address{index}"], preference));
        }
    }

    /// <summary>Replaces the forwarding rules of a domain.</summary>
    /// <param name="domain">The domain.</param>
    /// <param name="query">The query parameters.</param>
    private static void SetRules(FakeEnomDomain domain, IReadOnlyDictionary<string, string> query)
    {
        domain.Rules.Clear();
        for (var index = 1; query.ContainsKey($"address{index}"); index++)
        {
            domain.Rules.Add((query[$"address{index}"], query[$"forwardto{index}"]));
        }
    }

    /// <summary>Switches a service on or off.</summary>
    /// <param name="domain">The domain.</param>
    /// <param name="service">The service name.</param>
    /// <param name="enabled">The wanted state.</param>
    /// <returns>The XML document.</returns>
    private static string Toggle(FakeEnomDomain domain, string service, bool enabled)
    {
        if (string.Equals(service, "WPPS", StringComparison.OrdinalIgnoreCase))
        {
            domain.PrivacyEnabled = enabled;
        }
        else
        {
            domain.ForwardingEnabled = enabled;
        }

        return Ok(El("Service", service) + El("ServiceStatus", enabled ? "Enabled" : "Disabled"));
    }

    /// <summary>Decides the XML answer to a request.</summary>
    /// <param name="request">The request.</param>
    /// <returns>The XML document.</returns>
    private string Answer(RecordedRequest request)
    {
        var query = request.Query;
        if (query.GetValueOrDefault("uid") != Uid || query.GetValueOrDefault("pw") != Token)
        {
            return Fail(BadLogin);
        }

        var command = request.Command.ToLowerInvariant();
        if (command == "getbalance")
        {
            return Ok(El("Balance", "10.00") + El("DomainCount", Domains.Count));
        }

        if (command == "getdomains")
        {
            return ListDomains(query);
        }

        var sld = query.GetValueOrDefault("sld") ?? query.GetValueOrDefault("sld1");
        var tld = query.GetValueOrDefault("tld") ?? query.GetValueOrDefault("tld1");
        var name = $"{sld}.{tld}".ToLowerInvariant();
        return command switch
        {
            "getextattributes" => ExtendedAttributesOf(query.GetValueOrDefault("tld") ?? string.Empty),
            "check" => Check(name),
            "purchase" => Purchase(name, query),
            "tp_createorder" => CreateTransfer(name, query),
            "tp_getordersbydomain" => ListTransfers(name),
            "tp_cancelorder" => CancelTransfer(query),
            "getregistrationstatus" => RegistrationStatus(name),
            "pe_getdomainpricing" => DomainPricing(),
            _ => Domains.TryGetValue(name, out var domain) ? ForDomain(command, name, domain, query) : Fail(NotHeld),
        };
    }

    /// <summary>
    /// Answers a page of the domain list the way Enom's reference shows it: the entries in a <c>domain-list</c> section
    /// and the position of the next page, which is zero on the last one.
    /// </summary>
    /// <param name="query">The query parameters, which carry the position and the size of the page.</param>
    /// <returns>The XML document.</returns>
    private string ListDomains(IReadOnlyDictionary<string, string> query)
    {
        var start = int.Parse(query.GetValueOrDefault("start") ?? "1", CultureInfo.InvariantCulture);
        var display = int.Parse(query.GetValueOrDefault("display") ?? "25", CultureInfo.InvariantCulture);
        var ordered = Domains.OrderBy(pair => pair.Key, StringComparer.Ordinal).ToList();
        var page = ordered.Skip(start - 1).Take(display).ToList();
        var entries = page.Select(pair =>
        {
            var dot = pair.Key.IndexOf('.', StringComparison.Ordinal);
            return El(
                "domain",
                El("DomainNameID", 1)
                + El("sld", pair.Key[..dot])
                + El("tld", pair.Key[(dot + 1)..])
                + El("expiration-date", Expiry(pair.Value.Expires)));
        });
        var end = start - 1 + page.Count;
        return Ok(
            El("domain-list", string.Concat(entries))
            + El("StartPosition", start)
            + El("EndPosition", end)
            + El("NextRecords", end < ordered.Count ? end + 1 : 0)
            + El("TotalDomainCount", ordered.Count));
    }

    /// <summary>Answers the extended attributes of a top level domain.</summary>
    /// <param name="tld">The top level domain.</param>
    /// <returns>The XML document.</returns>
    private string ExtendedAttributesOf(string tld)
    {
        var listed = ExtendedAttributes.GetValueOrDefault(tld) ?? [];
        var attributes = listed.Select(attribute => El(
            "Attribute",
            El("ID", 1)
            + El("Name", attribute.Name)
            + El("Required", attribute.Required)
            + El("Options", string.Concat(attribute.Options.Select(
                option => El("Option", El("Value", option) + El("Title", option)))))));
        return Ok(El("Attributes", string.Concat(attributes)));
    }

    /// <summary>Answers a version 2 check.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The XML document.</returns>
    private string Check(string name)
    {
        var taken = Domains.ContainsKey(name) || TakenNames.Contains(name);
        var premium = name.StartsWith("premium.", StringComparison.Ordinal);
        var privacy = !name.EndsWith(".noprivacy", StringComparison.Ordinal);
        var properties = El(
            "Properties",
            El("MinRegYear", 1) + El("MaxRegYear", 5) + El("AllowWPPS", privacy));
        return Ok(El(
            "Domains",
            El(
                "Domain",
                El("Name", name)
                + El("RRPCode", taken ? 211 : 210)
                + El("RRPText", "text")
                + El("IsPremium", premium)
                + El("IsPlatinum", false)
                + El("IsEAP", false)
                + properties)));
    }

    /// <summary>Answers a purchase and registers the domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="query">The query parameters.</param>
    /// <returns>The XML document.</returns>
    private string Purchase(string name, IReadOnlyDictionary<string, string> query)
    {
        if (OutOfFunds)
        {
            return Fail(NoFunds);
        }

        if (Domains.ContainsKey(name) || TakenNames.Contains(name))
        {
            return Fail(Taken);
        }

        var years = int.Parse(query["numyears"], CultureInfo.InvariantCulture);
        var domain = new FakeEnomDomain
        {
            Expires = RegisteredAt.AddYears(years),
            Locked = query["unlockregistrar"] == "0",
            AutoRenew = query["renewname"] == "1",
            UsesEnomDns = query.ContainsKey("usedns"),
        };
        if (!domain.UsesEnomDns)
        {
            domain.Nameservers = NameserversOf(query);
        }

        StoreRegistrant(domain, query);
        Domains[name] = domain;
        var dates = El("RegistryCreateDate", Registry(RegisteredAt)) + El("RegistryExpDate", Registry(domain.Expires));
        return Ok(
            El("OrderID", 1234)
            + El("DomainInfo", dates)
            + El("TotalCharged", 9)
            + El("OrderStatus", "Success")
            + El("RRPCode", 200)
            + El("RRPText", "Command completed successfully"));
    }

    /// <summary>Answers how far the registration of a name has come.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The XML document.</returns>
    private string RegistrationStatus(string name)
    {
        if (Domains.ContainsKey(name))
        {
            return Ok(El("RegistrationStatus", "Registered"));
        }

        return Ok(El("RegistrationStatus", PendingRegistrations.Contains(name) ? "Processing" : "Null"));
    }

    /// <summary>Answers the price list of the account.</summary>
    /// <returns>The XML document.</returns>
    private string DomainPricing()
    {
        var products = Prices.Select(price => El(
            "product",
            El("tld", price.Tld)
            + El("registerprice", "99.99")
            + El("resellerpricereg", price.Register)
            + El("registerenabled", true)
            + El("renewprice", "99.99")
            + El("resellerpricerenew", price.Renew)
            + El("renewenabled", true)
            + El("transferprice", "99.99")
            + El("resellerpricetran", price.Transfer)
            + El("transferenabled", price.TransferEnabled)));
        return Ok(El("pricestructure", string.Concat(products) + El("count", Prices.Count)));
    }

    /// <summary>Answers the creation of a transfer order.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="query">The query parameters.</param>
    /// <returns>The XML document.</returns>
    private string CreateTransfer(string name, IReadOnlyDictionary<string, string> query)
    {
        if (query.GetValueOrDefault("authinfo1") != "valid-code")
        {
            return Fail(BadAuthorization);
        }

        var order = new FakeEnomTransferOrder
        {
            Id = FirstOrderId + TransferOrders.Count,
            Domain = name,
            Status = EnomTransferStatus.Processing,
        };
        TransferOrders.Add(order);
        return Ok(El("TransferOrderID", order.Id));
    }

    /// <summary>Answers the list of the transfer orders of a domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The XML document.</returns>
    private string ListTransfers(string name)
    {
        var orders = TransferOrders.Where(order => order.Domain == name).ToList();
        var listed = orders.Select(order => El(
            "TransferOrder",
            El("transferorderid", order.Id) + El("statusid", (int)order.Status)));
        return Ok(string.Concat(listed) + El("ordercount", orders.Count));
    }

    /// <summary>Answers the cancellation of a transfer order.</summary>
    /// <param name="query">The query parameters.</param>
    /// <returns>The XML document.</returns>
    private string CancelTransfer(IReadOnlyDictionary<string, string> query)
    {
        var id = long.Parse(query["transferorderid"], CultureInfo.InvariantCulture);
        var order = TransferOrders.Single(candidate => candidate.Id == id);
        if (order.Status is EnomTransferStatus.Complete or EnomTransferStatus.Canceled)
        {
            return Fail(PolicyRefusal);
        }

        order.Status = EnomTransferStatus.Canceled;
        return Ok(El("Success", "True"));
    }

    /// <summary>Answers a command about a domain the account holds.</summary>
    /// <param name="command">The command name in lower case.</param>
    /// <param name="name">The domain name.</param>
    /// <param name="domain">The domain.</param>
    /// <param name="query">The query parameters.</param>
    /// <returns>The XML document.</returns>
    private string ForDomain(
        string command,
        string name,
        FakeEnomDomain domain,
        IReadOnlyDictionary<string, string> query)
    {
        switch (command)
        {
            case "getdomaininfo":
                var status = El("expiration", Expiry(domain.Expires)) + El("registrationstatus", "Registered");
                return Ok(El("GetDomainInfo", El("domainname", name) + El("status", status)));
            case "extend":
                domain.Expires = domain.Expires.AddYears(int.Parse(query["numyears"], CultureInfo.InvariantCulture));
                return Ok(
                    El("Extension", "successful")
                    + El("OrderID", 77)
                    + El("RRPCode", 200)
                    + El("DomainInfo", El("RegistryExpDate", Registry(domain.Expires))));
            case "getreglock":
                return Ok(El("reg-lock", domain.Locked ? 1 : 0));
            case "setreglock":
                domain.Locked = query["unlockregistrar"] == "0";
                return Ok(El("reg-lock", "REGISTRAR-LOCK"));
            case "getrenew":
                return Ok(El("auto-renew", domain.AutoRenew ? 1 : 0));
            case "setrenew":
                domain.AutoRenew = query["renewflag"] == "1";
                return Ok(El("Success", "True"));
            case "getdns":
                var servers = string.Concat(domain.Nameservers.Select(server => El("dns", server)));
                return Ok(servers + El("UseDNS", domain.UsesEnomDns ? "default" : "custom"));
            case "modifyns":
                ModifyNameservers(domain, query);
                return Ok(El("RRPCode", 200));
            case "gethosts":
                return Ok(string.Concat(domain.Hosts.Select(Host)));
            case "sethosts":
                SetHosts(domain, query);
                return Ok(El("DomainRRP", "E"));
            case "getcontacts":
                return GetContacts(domain);
            case "contacts":
                StoreRegistrant(domain, query);
                return Ok(El("RRPCode", 200));
            case "purchaseservices":
                domain.PrivacyExists = true;
                domain.PrivacyEnabled = true;
                return Ok(El("RRPCode", 200));
            case "enableservices":
            case "disableservices":
                return Toggle(domain, query["service"], command == "enableservices");
            case "getforwarding":
                var rules = string.Concat(domain.Rules.Select(Rule));
                return Ok(rules + El("EmailForwardingEnabled", domain.ForwardingEnabled));
            case "forwarding":
                SetRules(domain, query);
                return Ok(El("EmailForwardingEnabled", domain.ForwardingEnabled));
            case "synchauthinfo":
                domain.AuthorizationMails++;
                return Ok(El("EPPEmailMessage", "sent"));
            default:
                throw new InvalidOperationException($"The fake Enom does not know the command {command}.");
        }
    }

    /// <summary>Writes one host record the way Enom lists it.</summary>
    /// <param name="host">The record.</param>
    /// <returns>The element.</returns>
    private static string Host((string Type, string Name, string Address, int? Preference) host)
    {
        return El(
            "host",
            El("name", host.Name)
            + El("type", host.Type)
            + El("address", host.Address)
            + El("mxpref", host.Preference ?? 10)
            + El("hostid", 1));
    }

    /// <summary>Writes one forwarding rule the way Enom lists it.</summary>
    /// <param name="rule">The rule.</param>
    /// <returns>The element.</returns>
    private static string Rule((string Alias, string Destination) rule)
    {
        return El("eforward", El("alias", rule.Alias) + El("forward-to", rule.Destination) + El("status", 0));
    }
}
