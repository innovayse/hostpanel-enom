namespace Innovayse.Hostpanel.Plugins.Enom.Infrastructure.Configuration;

/// <summary>
/// The names of the query parameters of Enom's reseller API, and the fixed values the plugin sends, defined once.
/// </summary>
internal static class EnomParameters
{
    /// <summary>The command to run.</summary>
    public const string Command = "command";

    /// <summary>The reseller account id.</summary>
    public const string Uid = "uid";

    /// <summary>The API token.</summary>
    public const string Pw = "pw";

    /// <summary>The answer format.</summary>
    public const string ResponseType = "responsetype";

    /// <summary>The value that asks for an XML answer.</summary>
    public const string Xml = "xml";

    /// <summary>The second level domain.</summary>
    public const string Sld = "SLD";

    /// <summary>The top level domain.</summary>
    public const string Tld = "TLD";

    /// <summary>The version of the check command.</summary>
    public const string Version = "Version";

    /// <summary>The version of the check command that answers the limits of the top level domain.</summary>
    public const int CheckVersion = 2;

    /// <summary>Asks the check to include the properties of the top level domain.</summary>
    public const string IncludeProperties = "IncludeProperties";

    /// <summary>The number of years.</summary>
    public const string NumYears = "NumYears";

    /// <summary>Asks Enom to refuse instead of queueing an order when the registry is under stress.</summary>
    public const string AllowQueuing = "AllowQueuing";

    /// <summary>Selects Enom's own nameservers.</summary>
    public const string UseDns = "UseDNS";

    /// <summary>The value of <see cref="UseDns"/> that selects Enom's own nameservers.</summary>
    public const string DefaultDns = "default";

    /// <summary>The prefix of the numbered nameserver parameters.</summary>
    public const string NameserverPrefix = "NS";

    /// <summary>Whether the registrar lock is off (1) or on (0), as Enom words it.</summary>
    public const string UnlockRegistrar = "UnlockRegistrar";

    /// <summary>Whether a domain or service renews by itself.</summary>
    public const string RenewName = "RenewName";

    /// <summary>The automatic renewal flag of the set renew command.</summary>
    public const string RenewFlag = "RenewFlag";

    /// <summary>The prefix of the registrant contact parameters.</summary>
    public const string RegistrantPrefix = "Registrant";

    /// <summary>The prefix of the technical contact parameters.</summary>
    public const string TechPrefix = "Tech";

    /// <summary>The prefix of the administrative contact parameters.</summary>
    public const string AdminPrefix = "Admin";

    /// <summary>The prefix of the auxiliary billing contact parameters.</summary>
    public const string AuxBillingPrefix = "AuxBilling";

    /// <summary>The contact type parameter of the contacts command.</summary>
    public const string ContactType = "ContactType";

    /// <summary>The contact type value of the registrant.</summary>
    public const string RegistrantContactType = "REGISTRANT";

    /// <summary>The service a command buys, switches on or switches off.</summary>
    public const string Service = "Service";

    /// <summary>The prefix of the numbered host name parameters.</summary>
    public const string HostNamePrefix = "HostName";

    /// <summary>The prefix of the numbered record type parameters.</summary>
    public const string RecordTypePrefix = "RecordType";

    /// <summary>The prefix of the numbered address parameters of host records and forwarding rules.</summary>
    public const string AddressPrefix = "Address";

    /// <summary>The prefix of the numbered mail preference parameters.</summary>
    public const string MxPreferencePrefix = "MXPref";

    /// <summary>The prefix of the numbered forwarding destination parameters.</summary>
    public const string ForwardToPrefix = "ForwardTo";

    /// <summary>The kind of transfer order.</summary>
    public const string OrderType = "OrderType";

    /// <summary>The order type that authorizes a transfer electronically.</summary>
    public const string AutoVerification = "Autoverification";

    /// <summary>The number of domains in a transfer order.</summary>
    public const string DomainCount = "DomainCount";

    /// <summary>The second level domain of the first domain of a transfer order.</summary>
    public const string FirstSld = "SLD1";

    /// <summary>The top level domain of the first domain of a transfer order.</summary>
    public const string FirstTld = "TLD1";

    /// <summary>The authorization code of the first domain of a transfer order.</summary>
    public const string FirstAuthInfo = "AuthInfo1";

    /// <summary>Turns the registrar lock on for the transferred domain.</summary>
    public const string Lock = "Lock";

    /// <summary>The number of an order.</summary>
    public const string TransferOrderId = "TransferOrderID";

    /// <summary>Asks Enom to mail the authorization code to the registrant.</summary>
    public const string EmailEpp = "EmailEPP";

    /// <summary>Asks Enom to synchronise the authorization code with the registry.</summary>
    public const string RunSynchAuthInfo = "RunSynchAutoInfo";

    /// <summary>The text Enom reads as yes in a switch parameter.</summary>
    public const string True = "True";

    /// <summary>The one year of a service purchase.</summary>
    public const int ServiceYears = 1;

    /// <summary>The position in the list of domains the page begins at, counted from one.</summary>
    public const string Start = "Start";

    /// <summary>How many domains a page of the list holds.</summary>
    public const string Display = "Display";

    /// <summary>The first number of a numbered parameter.</summary>
    public const int FirstIndex = 1;
}
