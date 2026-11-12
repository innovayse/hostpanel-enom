namespace Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

/// <summary>The type of a host record in an Enom zone. Values start at 1; 0 is not a type.</summary>
internal enum EnomHostType
{
    /// <summary>An IPv4 address.</summary>
    A = 1,

    /// <summary>An IPv6 address.</summary>
    Aaaa = 2,

    /// <summary>An alias to another name.</summary>
    Cname = 3,

    /// <summary>A mail exchanger with a preference.</summary>
    Mx = 4,

    /// <summary>Enom's mail easy record, which forwards mail to an address.</summary>
    Mxe = 5,

    /// <summary>A text record.</summary>
    Txt = 6,

    /// <summary>Enom's URL redirect record.</summary>
    Url = 7,

    /// <summary>Enom's frame redirect record.</summary>
    Frame = 8,
}
