namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// What an operation that puts a setting in a wanted state did: it changed the setting or found it as wanted.
/// </summary>
/// <param name="WasChanged">
/// <see langword="true"/> when the operation changed the setting, <see langword="false"/> when it was as wanted.
/// </param>
internal sealed record EnomChange(bool WasChanged)
{
    /// <summary>Gets the result of an operation that changed the setting.</summary>
    public static EnomChange Changed { get; } = new(true);

    /// <summary>Gets the result of an operation that found the setting as wanted.</summary>
    public static EnomChange Unchanged { get; } = new(false);
}
