namespace Innovayse.Hostpanel.Plugins.Enom.Domain.Enums;

/// <summary>
/// The system that produced an Enom response number, its first digit. The numbers are Enom's, from its published list
/// of
/// API error codes.
/// </summary>
internal enum EnomResponseSystem
{
    /// <summary>An unknown error.</summary>
    Unknown = 0,

    /// <summary>The command completed successfully.</summary>
    Success = 1,

    /// <summary>The registry reported an error.</summary>
    Registry = 2,

    /// <summary>A parameter failed validation.</summary>
    Validation = 3,

    /// <summary>Authentication failed.</summary>
    Authentication = 4,

    /// <summary>A payment failed.</summary>
    Payment = 5,

    /// <summary>Enom had a system fault.</summary>
    System = 6,

    /// <summary>A policy forbids the operation.</summary>
    Policy = 7,
}
