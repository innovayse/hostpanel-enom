namespace Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

/// <summary>
/// The system that produced an Enom response number, its first digit. The numbers are Enom's, from its published list
/// of API error codes; only the systems the plugin reacts to are listed.
/// </summary>
internal enum EnomResponseSystem
{
    /// <summary>An unknown error.</summary>
    Unknown = 0,

    /// <summary>Authentication failed.</summary>
    Authentication = 4,

    /// <summary>Enom had a system fault.</summary>
    System = 6,

    /// <summary>A policy forbids the operation.</summary>
    Policy = 7,
}
