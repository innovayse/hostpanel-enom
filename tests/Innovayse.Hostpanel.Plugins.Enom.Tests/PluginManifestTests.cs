using System.Text.Json;
using System.Text.Json.Serialization;
using Hostpanel.Sdk.Plugins.Enums;
using Hostpanel.Sdk.Plugins.Manifest;
using Hostpanel.Sdk.Plugins.Registrar;
using Innovayse.Hostpanel.Plugins.Enom.Application;
using Innovayse.Hostpanel.Plugins.Enom.Tests.Support;

namespace Innovayse.Hostpanel.Plugins.Enom.Tests;

/// <summary>The shipped <c>plugin.json</c>: it must read as the SDK's manifest and agree with the code.</summary>
public sealed class PluginManifestTests
{
    /// <summary>The smallest side of the plugin icon the listing accepts, in pixels.</summary>
    private const int MinIconSide = 32;

    /// <summary>The settings the host turns into the registrar connection of every call.</summary>
    private static readonly string[] ConnectionSettings =
        [EnomConfigKeys.AccountId, EnomConfigKeys.ApiKey, EnomConfigKeys.TestMode];

    /// <summary>
    /// Reads the manifest the way the SDK types describe it: camelCase names, enum names in any case.
    /// </summary>
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    /// <summary>Loads the manifest copied next to the test assembly.</summary>
    /// <returns>The manifest.</returns>
    private static PluginManifest Load()
    {
        return JsonSerializer.Deserialize<PluginManifest>(RepositoryFiles.ShippedManifestText(), Options)
            ?? throw new InvalidOperationException("The manifest is empty.");
    }

    /// <summary>Reads the help text of a setting in one language.</summary>
    /// <param name="manifest">The manifest.</param>
    /// <param name="language">The language key.</param>
    /// <param name="setting">The setting.</param>
    /// <returns>The help text.</returns>
    private static string Help(PluginManifest manifest, string language, PluginSetting setting)
    {
        return manifest.Locales[language][setting.Description!];
    }

    /// <summary>The manifest declares version 2, a registrar plugin, and the plugin id.</summary>
    [Fact]
    public void Manifest_DeclaresAV2RegistrarPlugin()
    {
        var manifest = Load();

        Assert.Equal(2, manifest.ManifestVersion);
        Assert.Equal(PluginType.Registrar, manifest.Type);
        Assert.Equal(EnomRegistrar.PluginId, manifest.Id);
        Assert.Matches("^[a-z0-9-]{1,64}$", manifest.Id);
        Assert.Equal("Innovayse", manifest.Author);
        Assert.True(manifest.ShowInIntegrations);
    }

    /// <summary>
    /// The entry point names the registrar class, and that class implements every interface the capabilities promise.
    /// </summary>
    [Fact]
    public void Manifest_EntryPointImplementsTheCapabilities()
    {
        var manifest = Load();

        var type = typeof(EnomRegistrar).Assembly.GetType(manifest.EntryPoint);

        Assert.Equal(typeof(EnomRegistrar), type);
        Assert.True(typeof(IRegistrarOperationsPlugin).IsAssignableFrom(type));
        Assert.Contains(PluginCapabilities.RegistrarOperations, manifest.Capabilities);
        Assert.Equal(
            manifest.Capabilities.Contains(PluginCapabilities.RegistrarEmailForwarding),
            typeof(IRegistrarEmailForwardingPlugin).IsAssignableFrom(type));
        Assert.Equal(
            manifest.Capabilities.Contains(PluginCapabilities.RegistrarDnsManagement),
            typeof(IRegistrarDnsManagementPlugin).IsAssignableFrom(type));
        Assert.Equal(
            manifest.Capabilities.Contains(PluginCapabilities.RegistrarWhois),
            typeof(IRegistrarWhoisPlugin).IsAssignableFrom(type));
        Assert.True(typeof(IRegistrarDomainListPlugin).IsAssignableFrom(type));
        Assert.Contains(PluginCapabilities.RegistrarDomainList, manifest.Capabilities);
        Assert.Equal(3, manifest.Capabilities.Count);
    }

    /// <summary>
    /// The plugin compiles against the SDK that has the registrar contract, the plugin HTTP helper and the domain list
    /// interface, 3.19 or later, the release it is pinned to.
    /// </summary>
    [Fact]
    public void Plugin_IsBuiltAgainstTheRegistrarSdk()
    {
        var sdk = typeof(EnomRegistrar).Assembly.GetReferencedAssemblies().Single(name => name.Name == "Hostpanel.Sdk");

        Assert.NotNull(sdk.Version);
        Assert.True(sdk.Version >= new Version(3, 19, 0, 0));
    }

    /// <summary>The manifest version equals the assembly version, so a release cannot ship a stale manifest.</summary>
    [Fact]
    public void Manifest_VersionMatchesTheAssembly()
    {
        var assemblyVersion = typeof(EnomRegistrar).Assembly.GetName().Version;

        Assert.NotNull(assemblyVersion);
        Assert.Equal(
            Version.Parse(Load().Version),
            new Version(assemblyVersion.Major, assemblyVersion.Minor, assemblyVersion.Build));
    }

    /// <summary>
    /// The settings are exactly the ones the connection is made of, typed: the token is a secret, and test mode is a
    /// switch.
    /// </summary>
    [Fact]
    public void Manifest_DeclaresTheConnectionSettings()
    {
        var settings = Load().GetSettings().ToDictionary(s => s.Key);

        Assert.Equal(ConnectionSettings.Order(StringComparer.Ordinal), settings.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(PluginSettingType.Text, settings["account_id"].Type);
        Assert.True(settings["account_id"].Required);
        Assert.Equal(PluginSettingType.Secret, settings["api_key"].Type);
        Assert.True(settings["api_key"].Required);
        Assert.Equal(PluginSettingType.Boolean, settings["test_mode"].Type);
        Assert.Equal("true", settings["test_mode"].Default);
    }

    /// <summary>
    /// The test mode switch is on until the admin turns it off, so every language says in its help that nothing is
    /// really registered while it is on, and the code reads the same default the manifest declares.
    /// </summary>
    [Fact]
    public void Manifest_TestModeHelpWarnsThatNothingIsRegisteredWhileItIsOn()
    {
        var manifest = Load();
        var setting = manifest.GetSettings().Single(s => s.Key == EnomConfigKeys.TestMode);

        Assert.Equal(EnomConfigKeys.TestModeDefault.ToString().ToLowerInvariant(), setting.Default);
        Assert.Contains("nothing is really registered", Help(manifest, "en", setting), StringComparison.Ordinal);
        Assert.Contains("ничего не регистрируется", Help(manifest, "ru", setting), StringComparison.Ordinal);
        Assert.Contains("ոչինչ իրականում չի գրանցվում", Help(manifest, "hy", setting), StringComparison.Ordinal);
    }

    /// <summary>The description tells an admin that a zone is rewritten as a whole, so a change can be lost.</summary>
    [Fact]
    public void Manifest_DescriptionWarnsAboutTheWholeZoneRewrite()
    {
        Assert.Contains("rewrites a DNS zone as a whole", Load().Description, StringComparison.Ordinal);
    }

    /// <summary>
    /// The settings declare which member of the connection each one fills, so the host builds the connection from
    /// them whatever they are called. The account id is the account name.
    /// </summary>
    [Fact]
    public void Manifest_DeclaresTheConnectionRoleOfEverySetting()
    {
        var roles = Load().GetSettings().ToDictionary(setting => setting.Key, setting => setting.ConnectionRole);

        Assert.Equal(RegistrarConnectionRole.AccountName, roles["account_id"]);
        Assert.Equal(RegistrarConnectionRole.ApiKey, roles["api_key"]);
        Assert.Equal(RegistrarConnectionRole.TestMode, roles["test_mode"]);
        Assert.Equal(3, roles.Count);
    }

    /// <summary>English, Russian and Armenian define the same keys, none of them empty.</summary>
    [Fact]
    public void Manifest_DefinesTheSameTextKeysInEveryLanguage()
    {
        var locales = Load().Locales;

        Assert.Equal(new[] { "en", "hy", "ru" }, locales.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
        foreach (var (name, texts) in locales)
        {
            Assert.Equal(
                locales["en"].Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray(),
                texts.Keys.OrderBy(k => k, StringComparer.Ordinal).ToArray());
            Assert.All(
                texts.Values,
                text => Assert.False(string.IsNullOrWhiteSpace(text), $"A text of locale {name} is empty."));
        }
    }

    /// <summary>Every label and description of a setting is a text key that exists in the English locale.</summary>
    [Fact]
    public void Manifest_SettingTextsAreKeysOfTheEnglishLocale()
    {
        var manifest = Load();

        foreach (var setting in manifest.GetSettings())
        {
            Assert.Contains(setting.Label, manifest.Locales["en"].Keys);
            Assert.NotNull(setting.Description);
            Assert.Contains(setting.Description, manifest.Locales["en"].Keys);
        }
    }

    /// <summary>
    /// The icon the manifest names ships with the plugin and is the official Enom app icon as a PNG, square and at
    /// least <see cref="MinIconSide"/> pixels on a side, so it stays readable at small sizes and on dark backgrounds.
    /// </summary>
    [Fact]
    public void Manifest_IconIsTheOfficialSquareAppIconAsAPng()
    {
        var icon = Load().Icon;

        Assert.Equal("assets/icon.png", icon);
        var size = RepositoryFiles.ReadPngSize(RepositoryFiles.ShippedIconBytes());
        Assert.NotNull(size);
        Assert.Equal(size.Value.Width, size.Value.Height);
        Assert.True(size.Value.Width >= MinIconSide, "The icon must be at least " + MinIconSide + " pixels wide.");
    }

    /// <summary>
    /// The PNG reader takes the size from a signed image header and refuses a file that is not a PNG, so the icon
    /// test below cannot pass on the wrong kind of file.
    /// </summary>
    [Fact]
    public void ReadPngSize_ReadsASignedHeaderAndRefusesAnythingElse()
    {
        var png = new byte[24];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }.CopyTo(png, 0);
        "IHDR"u8.CopyTo(png.AsSpan(12));
        png[19] = 192;
        png[23] = 96;

        Assert.Equal((192, 96), RepositoryFiles.ReadPngSize(png));
        Assert.Null(RepositoryFiles.ReadPngSize(new byte[24]));
        Assert.Null(RepositoryFiles.ReadPngSize([1, 2, 3]));
    }
}
