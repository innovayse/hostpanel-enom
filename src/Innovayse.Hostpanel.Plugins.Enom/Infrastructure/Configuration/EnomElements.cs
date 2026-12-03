namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

/// <summary>
/// The names of the elements of Enom's XML answers that the plugin reads, defined once. Names are compared without
/// regard to case.
/// </summary>
internal static class EnomElements
{
    /// <summary>The root element of every answer.</summary>
    public const string Root = "interface-response";

    /// <summary>The number of errors; above zero the command failed.</summary>
    public const string ErrorCount = "ErrCount";

    /// <summary>Says the whole answer arrived.</summary>
    public const string Done = "Done";

    /// <summary>The value of <see cref="Done"/> for an answer that arrived whole.</summary>
    public const string DoneValue = "true";

    /// <summary>A six digit response number.</summary>
    public const string ResponseNumber = "ResponseNumber";

    /// <summary>The registry return code.</summary>
    public const string RrpCode = "RRPCode";

    /// <summary>The list of domains of a version 2 check.</summary>
    public const string Domains = "Domains";

    /// <summary>One domain of a version 2 check.</summary>
    public const string Domain = "Domain";

    /// <summary>Marks a premium domain.</summary>
    public const string IsPremium = "IsPremium";

    /// <summary>Marks a platinum domain.</summary>
    public const string IsPlatinum = "IsPlatinum";

    /// <summary>Marks a domain in an early access period.</summary>
    public const string IsEap = "IsEAP";

    /// <summary>The properties of the top level domain.</summary>
    public const string Properties = "Properties";

    /// <summary>The fewest years of a registration.</summary>
    public const string MinRegYear = "MinRegYear";

    /// <summary>The most years of a registration.</summary>
    public const string MaxRegYear = "MaxRegYear";

    /// <summary>Says whether the privacy service is allowed.</summary>
    public const string AllowWpps = "AllowWPPS";

    /// <summary>The status of an order.</summary>
    public const string OrderStatus = "OrderStatus";

    /// <summary>The section of an order answer that holds the dates of the domain.</summary>
    public const string DomainInfo = "DomainInfo";

    /// <summary>The registration status of a domain that is registered and active.</summary>
    public const string RegisteredStatus = "Registered";

    /// <summary>The registry expiry of a domain.</summary>
    public const string RegistryExpDate = "RegistryExpDate";

    /// <summary>The section of the domain information answer.</summary>
    public const string GetDomainInfo = "GetDomainInfo";

    /// <summary>The status section of the domain information answer.</summary>
    public const string Status = "status";

    /// <summary>The expiry of a domain.</summary>
    public const string Expiration = "expiration";

    /// <summary>The registration status of a domain.</summary>
    public const string RegistrationStatus = "registrationstatus";

    /// <summary>The lock state.</summary>
    public const string RegLock = "reg-lock";

    /// <summary>The automatic renewal flag, as the renewal answer writes it.</summary>
    public const string AutoRenew = "auto-renew";

    /// <summary>The automatic renewal flag, as the other renewal documentation writes it.</summary>
    public const string RenewName = "RenewName";

    /// <summary>One nameserver.</summary>
    public const string Dns = "dns";

    /// <summary>Whether the domain uses Enom's nameservers.</summary>
    public const string UseDns = "UseDNS";

    /// <summary>The section of the extended attributes answer that holds the attributes.</summary>
    public const string Attributes = "Attributes";

    /// <summary>One extended attribute.</summary>
    public const string Attribute = "Attribute";

    /// <summary>
    /// The name of an extended attribute, which is also the name of the parameter that carries its value.
    /// </summary>
    public const string AttributeName = "Name";

    /// <summary>
    /// Says whether an extended attribute is required: 1 for required, 0 for optional, 2 for conditional.
    /// </summary>
    public const string AttributeRequired = "Required";

    /// <summary>The section that lists the values an extended attribute accepts.</summary>
    public const string AttributeOptions = "Options";

    /// <summary>One value an extended attribute accepts.</summary>
    public const string AttributeOption = "Option";

    /// <summary>The value of an option of an extended attribute.</summary>
    public const string AttributeOptionValue = "Value";

    /// <summary>The section of the contacts answer.</summary>
    public const string GetContacts = "GetContacts";

    /// <summary>The registrant contact.</summary>
    public const string Registrant = "Registrant";

    /// <summary>Says whether the privacy service is allowed for the domain.</summary>
    public const string WppsAllowed = "WPPSAllowed";

    /// <summary>Says whether the domain has a privacy subscription.</summary>
    public const string WppsExists = "WPPSExists";

    /// <summary>Says whether the privacy service is switched on.</summary>
    public const string WppsEnabled = "WPPSEnabled";

    /// <summary>One host record.</summary>
    public const string Host = "host";

    /// <summary>The name of a host record.</summary>
    public const string HostName = "name";

    /// <summary>The type of a host record.</summary>
    public const string HostType = "type";

    /// <summary>The address of a host record.</summary>
    public const string HostAddress = "address";

    /// <summary>The preference of a host record.</summary>
    public const string HostPreference = "mxpref";

    /// <summary>One forwarding rule.</summary>
    public const string ForwardingRule = "eforward";

    /// <summary>The mailbox name of a forwarding rule.</summary>
    public const string Alias = "alias";

    /// <summary>The destination of a forwarding rule.</summary>
    public const string ForwardTo = "forward-to";

    /// <summary>Says whether the forwarding service is switched on.</summary>
    public const string EmailForwardingEnabled = "EmailForwardingEnabled";

    /// <summary>One transfer order.</summary>
    public const string TransferOrder = "TransferOrder";

    /// <summary>The number of a transfer order.</summary>
    public const string TransferOrderId = "transferorderid";

    /// <summary>The status number of a transfer order.</summary>
    public const string StatusId = "statusid";

    /// <summary>The number of domains in the account.</summary>
    public const string DomainCount = "DomainCount";

    /// <summary>The section of a domain list answer that holds the entries.</summary>
    public const string DomainList = "domain-list";

    /// <summary>One domain of a domain list answer.</summary>
    public const string ListedDomain = "domain";

    /// <summary>The second level label of a listed domain.</summary>
    public const string ListedSld = "sld";

    /// <summary>The top level domain of a listed domain.</summary>
    public const string ListedTld = "tld";

    /// <summary>The expiry of a listed domain.</summary>
    public const string ExpirationDate = "expiration-date";

    /// <summary>The position where the next page of a domain list begins; zero or missing on the last page.</summary>
    public const string NextRecords = "NextRecords";

    /// <summary>The section of a price list answer that holds the entries.</summary>
    public const string PriceStructure = "pricestructure";

    /// <summary>One entry of a price list: a top level domain.</summary>
    public const string PriceProduct = "product";

    /// <summary>The top level domain of a price list entry.</summary>
    public const string PriceTld = "tld";

    /// <summary>The price the account pays for a registration.</summary>
    public const string ResellerRegisterPrice = "resellerpricereg";

    /// <summary>Says whether a registration is sold.</summary>
    public const string RegisterEnabled = "registerenabled";

    /// <summary>The price the account pays for a renewal.</summary>
    public const string ResellerRenewPrice = "resellerpricerenew";

    /// <summary>Says whether a renewal is sold.</summary>
    public const string RenewEnabled = "renewenabled";

    /// <summary>The price the account pays for a transfer in.</summary>
    public const string ResellerTransferPrice = "resellerpricetran";

    /// <summary>Says whether a transfer in is sold.</summary>
    public const string TransferEnabled = "transferenabled";
}
