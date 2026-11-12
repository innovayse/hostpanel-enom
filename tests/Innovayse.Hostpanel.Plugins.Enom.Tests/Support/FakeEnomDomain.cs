namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

/// <summary>The state the fake Enom keeps for one domain of the reseller account.</summary>
internal sealed class FakeEnomDomain
{
    /// <summary>Gets or sets when the registration ends.</summary>
    public DateTimeOffset Expires { get; set; }

    /// <summary>Gets or sets a value indicating whether the registrar lock is on.</summary>
    public bool Locked { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the domain renews by itself.</summary>
    public bool AutoRenew { get; set; }

    /// <summary>Gets or sets the nameservers, in order.</summary>
    public List<string> Nameservers { get; set; } = ["dns1.name-services.com", "dns2.name-services.com"];

    /// <summary>Gets or sets a value indicating whether the domain uses Enom's own nameservers.</summary>
    public bool UsesEnomDns { get; set; } = true;

    /// <summary>Gets the host records as type, host name, address and preference.</summary>
    public List<(string Type, string Name, string Address, int? Preference)> Hosts { get; } = [];

    /// <summary>Gets or sets a value indicating whether the top level domain allows the privacy service.</summary>
    public bool PrivacyAllowed { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the domain has a privacy subscription.</summary>
    public bool PrivacyExists { get; set; }

    /// <summary>Gets or sets a value indicating whether the privacy service is switched on.</summary>
    public bool PrivacyEnabled { get; set; }

    /// <summary>Gets or sets a value indicating whether e-mail forwarding is switched on.</summary>
    public bool ForwardingEnabled { get; set; }

    /// <summary>Gets the forwarding rules as mailbox name and destination.</summary>
    public List<(string Alias, string Destination)> Rules { get; } = [];

    /// <summary>
    /// Gets the registrant contact fields as sent to the contacts command, by field name without the prefix.
    /// </summary>
    public Dictionary<string, string> Registrant { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Gets or sets how many times the authorization code was mailed.</summary>
    public int AuthorizationMails { get; set; }
}
