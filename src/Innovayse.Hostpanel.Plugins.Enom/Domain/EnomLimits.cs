namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>The limits Enom's reseller API documents, defined once.</summary>
internal static class EnomLimits
{
    /// <summary>The fewest years a registration, transfer or renewal runs.</summary>
    public const int MinYears = 1;

    /// <summary>
    /// The most years a registration or renewal runs; some top level domains allow less, which Enom reports on a check.
    /// </summary>
    public const int MaxYears = 10;

    /// <summary>The most nameservers a domain can delegate to.</summary>
    public const int MaxNameservers = 12;

    /// <summary>The most host records one call can write.</summary>
    public const int MaxHostRecords = 50;

    /// <summary>The most domains one page of the list of the account holds; the most Enom's list command allows.</summary>
    public const int ListPageSize = 100;

    /// <summary>The longest mailbox name of an e-mail forwarding rule.</summary>
    public const int MaxForwardingAliasLength = 30;

    /// <summary>
    /// How far apart two readings of one expiry may be and still be the same expiry. Enom writes dates without a time
    /// zone and different commands may use different zones, so the readings of one moment can differ by hours; a
    /// renewal moves the expiry by a year at least, so a whole day cannot hide one.
    /// </summary>
    public static readonly TimeSpan ExpiryTolerance = TimeSpan.FromDays(1);
}
