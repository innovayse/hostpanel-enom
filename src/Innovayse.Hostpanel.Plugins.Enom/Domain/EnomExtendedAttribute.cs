namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>One extra field a top level domain's registry requires beyond the contact, as Enom describes it.</summary>
/// <param name="Name">The name of the field, which is also the name of the parameter that carries its value.</param>
/// <param name="Required"><see langword="true"/> when a registration or transfer must give the field.</param>
/// <param name="Options">The values the field accepts, or an empty list when it accepts free text.</param>
internal sealed record EnomExtendedAttribute(string Name, bool Required, IReadOnlyList<string> Options);
