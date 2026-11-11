# The plugin

> **Required:** every member documented, every block braced, every change tested.
> [documentation.md](documentation.md) · [code-style.md](code-style.md) · [testing.md](testing.md)

This repository holds one Hostpanel registrar plugin, published by Innovayse. The plugin contract
is the `Hostpanel.Sdk` NuGet package, pinned to one released version in
`Directory.Packages.props`. Move the pin deliberately, with a `CHANGELOG.md` entry.

## Layout

```
src/Innovayse.Hostpanel.Plugins.<Name>/
  plugin.json                  the manifest the host reads
  Domain/                      pure rules and value types: names, dates, phone numbers, failure classification, the typed exception
    Enums/                     the enums, with explicit values where they are stored or sent
  Application/                 the entry point (<Name>Registrar), the operations it delegates to and the helpers they share
    Interfaces/                ports: the calls the plugin makes to the vendor, one I<Name><Area>Api per area
    Enums/                     the enums of this layer
  Infrastructure/              everything that touches the outside world
    Configuration/             the vendor's endpoints and the names of its parameters and elements
    (files)                    the transport, the XML reader, one client per area implementing a port; the vendor's wire shapes are read there and mapped to Domain types before they leave
tests/Innovayse.Hostpanel.Plugins.<Name>.Tests/   mirrors src/, plus Architecture/ and Support/
```

Dependencies point inward only: Infrastructure may use Application and Domain, Application may
use Domain, Domain uses nothing of ours. The entry point is the one Application class allowed
to build the Infrastructure client, because the host creates the plugin and the plugin has to
compose itself. `Architecture/LayerDependencyTests` enforces this.

## The manifest (`plugin.json`)

- `id` is the plugin id: lower case, digits and single hyphens, never changed after release.
- `author` is `Innovayse`. `type` is `Registrar`. `sdkVersion` matches the SDK the plugin builds against.
- `entryPoint` is the full name of the registrar class,
  `Innovayse.Hostpanel.Plugins.<Name>.Application.<Name>Registrar`, and must be updated if the class moves.
- `capabilities` lists `registrarOperations` and one entry for each optional interface the class implements, no more and no fewer; `PluginManifestTests` compares the list with the class.
- The connection (account id, API token, test mode) arrives with every call as the SDK's `RegistrarConnection`, built by the host from the settings declared here; the plugin keeps no state between calls.
- `settings` declares every setting the code reads. A secret setting has `"type": "secret"`; the host
  stores it encrypted and never shows it again. `PluginManifestTests` fails when the code reads a
  key the manifest does not declare.
- `version` equals `<Version>` in the project file and the release tag, without the `v`.

## What a plugin may and may not do

- **Never carry the host's assemblies.** The SDK and the HTTP factory package are referenced with
  `ExcludeAssets="runtime"`: the host already loads them, and a second copy breaks every cast.
  The host also refuses a package holding an assembly it reserves. The package holds exactly
  the plugin assembly, `plugin.json`, `CHANGELOG.md`, `assets/icon.svg` (the icon the manifest names) and the `screenshots/` images before signing.
- **Take the account from the call's `RegistrarConnection`**, never from a field or a static. Reach the network only through the host's `IPanelTransport`; never create an `HttpClient`.
- **Never log or report a credential, a token, a card detail or a vendor response body.**
- **A success is only what the vendor did.** Every retry is read against the vendor's own state first, and an unknown or temporary answer throws; only a clear final refusal becomes a refusal, decided from the vendor's numeric codes and never from text that can echo the caller's input.
- **A request address that carries credentials is never logged or put in an exception**, and an exception from the HTTP client is replaced by one that names the command and the fault only.
- **No outbound call except to the vendor's own hosts.** The address is chosen by the plugin from the connection's test mode, never taken from a setting.
- **No external product names, internal system names or real merchant data** in code, comments,
  fixtures or documentation.

## Signing and release

An uploaded package carries a detached Ed25519 signature, `plugin.sig`, at its root. The host
verifies it at install and before load against the public keys its operator trusts. The
private key never enters this repository, a pull request or a developer machine.

1. Bump `<Version>` in the project file, `version` in `plugin.json`, and add a `CHANGELOG.md` section headed `## [X.Y.Z]` with at least 10 characters of notes: the file ships inside the package, the marketplace shows that section as the release notes, and the release stops without it.
2. Merge to `main`; `ci.yml` must be green (build with warnings as errors, tests, package check).
3. Push the tag `vX.Y.Z`. `release.yml` verifies the tag equals the project and manifest versions,
   builds and tests, then stops at the protected `release` environment, which needs a reviewer.
4. After approval the job stages the two files, builds the signer from a pinned commit of the
   public Hostpanel repository (`HOSTPANEL_SIGNER_REF`), signs the folder with the environment
   secrets `PLUGIN_SIGNING_KEY` (the base64 of the 32-byte private key) and
   `PLUGIN_SIGNING_KEY_ID`, zips `plugin.json`, the assembly and `plugin.sig`, and attaches the
   zip and its SHA-256 to a GitHub release.
   The `publish` job then uploads that same zip, downloaded from the release, to the plugin
   marketplace with `HOSTPANEL_PLUGINS_API_KEY`; a re-run reuses the release and never signs twice.
5. Operators add the public key under the host's `PluginSigning:OperatorKeys` (key id and the
   base64 of the 32-byte public key), then upload the zip on the Plugins page.

The signer is pinned to a commit, never a branch, so the tool that touches the key cannot change
under a release. The signing format is the host's own; a plugin repository never reimplements it.
Removing a trusted key is the only revocation today, and an older signed version stays
installable for as long as its key is trusted.
