using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Enom.Application;
using Microsoft.Extensions.Configuration;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

/// <summary>
/// A plugin wired to a fake Enom, with the fixtures the tests share: the connection, a valid contact and the
/// addressing of domains. Only the HTTP boundary and the logger are fakes; the plugin is the real one.
/// </summary>
internal sealed class EnomHarness
{
    /// <summary>Initializes the harness with an empty account.</summary>
    public EnomHarness()
    {
        Server = new FakeEnomServer();
        Logger = new RecordingLogger();
        Plugin = new EnomRegistrar(new FakePanelTransport(Server), new ConfigurationBuilder().Build(), Logger);
        Connection = new RegistrarConnection(FakeEnomServer.Uid, FakeEnomServer.Token, null, null, true);
    }

    /// <summary>Gets the fake Enom the plugin talks to.</summary>
    public FakeEnomServer Server { get; }

    /// <summary>Gets the logger the plugin writes to.</summary>
    public RecordingLogger Logger { get; }

    /// <summary>Gets the plugin under test.</summary>
    public EnomRegistrar Plugin { get; }

    /// <summary>Gets the connection of the account the fake accepts, in test mode.</summary>
    public RegistrarConnection Connection { get; }

    /// <summary>Gets a valid registrant contact: an international phone number and a two letter country.</summary>
    public static RegistrarContact Contact { get; } = new(
        "Ada",
        "Lovelace",
        null,
        "ada@example.test",
        "+1.5550100",
        "1 Example Street",
        null,
        "Example City",
        "Example State",
        "00000",
        "US");

    /// <summary>Addresses a domain the way the host does.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The domain.</returns>
    public static RegistrarDomain Domain(string name)
    {
        return new RegistrarDomain(name, name);
    }

    /// <summary>Builds the context of an operation that needs only the account and a domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <returns>The context.</returns>
    public RegistrarDomainContext On(string name)
    {
        return new RegistrarDomainContext(Connection, Domain(name));
    }

    /// <summary>Builds the context of a switch.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="enabled">The wanted state.</param>
    /// <returns>The context.</returns>
    public RegistrarFlagContext Flag(string name, bool enabled)
    {
        return new RegistrarFlagContext(Connection, Domain(name), enabled);
    }

    /// <summary>Builds the context of a registration of a domain.</summary>
    /// <param name="name">The domain name.</param>
    /// <param name="whoisPrivacy">Whether the registration asks for privacy.</param>
    /// <returns>The context.</returns>
    public RegistrarRegisterContext Register(string name, bool whoisPrivacy = false)
    {
        return new RegistrarRegisterContext(Connection, name, 2, whoisPrivacy, true, [], Contact);
    }
}
