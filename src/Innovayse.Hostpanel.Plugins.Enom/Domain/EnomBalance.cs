namespace Innovayse.Hostpanel.Plugins.Enom.Domain;

/// <summary>
/// What Enom answers about the account itself; the money is not read, because the plugin never needs it.
/// </summary>
/// <param name="DomainCount">The number of domains in the account; zero or more.</param>
internal sealed record EnomBalance(int DomainCount);
