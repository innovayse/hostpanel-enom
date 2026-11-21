namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

/// <summary>One extended attribute the fake Enom lists for a top level domain.</summary>
/// <param name="Name">
/// The name of the attribute, which is also the name of the parameter that carries its value.
/// </param>
/// <param name="Required">Enom's marker: 1 for required, 0 for optional, 2 for conditional.</param>
/// <param name="Options">The values the attribute accepts, or an empty list for free text.</param>
internal sealed record FakeEnomExtendedAttribute(string Name, int Required, IReadOnlyList<string> Options);
