# Hostpanel Enom plugin

[Hostpanel](https://github.com/innovayse/hostpanel) |
[Documentation](https://hostpanel.innovayse.com/docs/) |
[Enom on the plugin marketplace](https://plugins-hostpanel.innovayse.com/plugins/enom) |
[Discord](https://discord.gg/NfqTkyTgD)

A domain registrar plugin for [Hostpanel](https://github.com/innovayse/hostpanel), published by Innovayse. It sells and
manages domains through an Enom reseller account: registration, transfers in and out, renewal, nameservers, contacts,
DNS records, e-mail forwarding, WHOIS privacy and the WHOIS lookup. It is an external plugin: a separate .NET class library
that references only the published `Hostpanel.Sdk` package.

- Plugin id: `enom`, type `Registrar`, manifest version 2.
- SDK: `Hostpanel.Sdk` **3.6.0**, the first release with the registrar contract, pinned in `Directory.Packages.props`.
- Target: `net8.0`.
- License: proprietary, all rights reserved by Innovayse (see `LICENSE`).

## What it does

One plugin serves one Enom reseller account. The account arrives with every call, and the plugin keeps no state between calls.
Every operation reads Enom's own state before it changes anything, so a retry after a lost answer ends in the same state and
answers a success.

| Host operation | Enom command | Notes |
|---|---|---|
| Check availability | `Check` (version 2) | A premium name or a name in an early access period is not available, because the plugin sells at the ordinary price only. |
| Register | `GetDomainInfo`, `Check`, `Purchase` | A domain the account already holds is already applied with the same reference and is not bought again. Never queued (`AllowQueuing=0`), locked, nameservers as sent or Enom's own. Privacy, when asked for, is bought for the registered domain afterwards. |
| Transfer in | `TP_CreateOrder` (auto verification) | An order under way or complete, or the domain already held, is already applied. The order answers that it needs polling. |
| Check a pending order | `GetDomainInfo`, `TP_GetOrdersByDomain` | Active once the account holds the domain; a failed or cancelled order is a refusal, not an endless poll. |
| Cancel a transfer | `TP_GetOrdersByDomain`, `TP_CancelOrder` | The latest order decides: already off is already applied, complete is refused. |
| Prepare an outgoing transfer | `GetRegLock`, `SetRegLock`, `SynchAuthInfo` | Unlocks the domain and has Enom mail a new authorization code to the registrant, on every call. |
| Read the authorization code | none | Not supported: Enom mails the code and never reveals it. |
| Renew | `GetDomainInfo`, `Extend` | Already applied when Enom's expiry is at or past the host's expiry plus the years, with one day of tolerance because Enom's dates carry no time zone. |
| Nameservers | `GetDNS`, `ModifyNS` | The same list in the same order is already applied. |
| Auto renew, registrar lock | `GetRenew`/`SetRenew`, `GetRegLock`/`SetRegLock` | Read first, changed only when different. |
| WHOIS privacy | `GetContacts`, `PurchaseServices`, `EnableServices`, `DisableServices` | ID Protect is bought once (one year, set to renew), then switched on and off. |
| Contact | `GetContacts`, `Contacts` | Phone numbers must be international; the plugin converts them to `+code.number` and refuses a national number instead of guessing a country code. |
| DNS records | `GetDNS`, `GetHosts`, `SetHosts` | Only for a domain on Enom's nameservers, otherwise not supported. Enom rewrites a zone at a time, so every change reads the zone and writes it back whole, keeping records of types the host has no name for. Records are found by type, host and value, never by id. NS and SRV records are not supported. |
| E-mail forwarding | `GetForwarding`, `Forwarding`, `EnableServices`, `DisableServices` | Only for a domain on Enom's nameservers. Enom rewrites the list of rules at a time. |
| DNS management switch | `GetDNS`, `ModifyNS` | On means Enom's own nameservers. Off is already applied for a zone Enom does not host and not supported for one it hosts, because Enom has no separate off. |
| WHOIS lookup | `GetWhoisContact` | |
| Price list | none | Not supported: Enom prices every top level domain and product separately. |
| Connection test | `GetBalance` | Answers instead of throwing; reports the number of domains. |

Optional interfaces implemented: `IRegistrarEmailForwardingPlugin`, `IRegistrarDnsManagementPlugin` and
`IRegistrarWhoisPlugin`, with the matching capabilities in `plugin.json`.

Known limits, each one a refusal or a not supported answer and never a silent drop:

- A transfer that asks for WHOIS privacy is refused: Enom sells privacy inside a transfer order at a price the plugin cannot
  read. Transfer first, then switch privacy on after the transfer completes.
- A contact with an organization is refused by Enom unless a job title is sent, and the host's contact has none.
- The TTL of a DNS record cannot be set or read through Enom's host record commands; records are reported with a TTL of zero
  and a TTL change is not applied.
- Names that need an IDN code (punycode labels) are refused.

## Settings

Configured on the Integrations page after installing the plugin. The host builds the registrar connection of every call from them.

| Key | Type | Required | Meaning |
|---|---|---|---|
| `account_name` | text | yes | The login id of the Enom reseller account. |
| `api_key` | secret | yes | The API token of the same account. Stored encrypted by the host and never logged. |
| `test_mode` | switch, on by default | no | Sends every call to Enom's test environment (`resellertest.enom.com`). Switch it off only with live credentials. |

The address of the API is never a setting. The credentials travel in the query string, so the plugin sends them only to
`reseller.enom.com` or `resellertest.enom.com`, chosen by the test mode. Enom also requires the address of the panel in the
account's list of allowed IP addresses (for the test environment, in the test account's own list).

## Security

- Enom takes the login and the token in the query string. The request address is built in one place, handed to the host's
  transport and dropped: it is never logged, never put in an exception, and an exception of the HTTP client is replaced by one
  that names the command and the fault only.
- Answers are XML read with DTD processing prohibited, no resolver and a size cap.
- A refusal is decided from Enom's numeric response numbers (by system, error and parameter digits) and registry return codes,
  never from Enom's text, which echoes what the caller sent. A temporary fault and every refusal the plugin does not recognise
  throw, so the host treats the operation as unfinished and retries it.
- Secrets and contact details print masked: the account record, the contact, the transfer request, the forwarding rules and
  the WHOIS record override their printed form, and the tests check it.

## Install

1. Download the signed ZIP from the plugin page on the [plugin marketplace](https://plugins-hostpanel.innovayse.com/plugins/enom) and check it against the `.sha256` file.
2. Add the public key of the release to the host: `PluginSigning__OperatorKeys__0__KeyId` and
   `PluginSigning__OperatorKeys__0__PublicKey`. A package signed with an unknown key is refused with `PLUGIN_SIGNATURE_KEY_UNKNOWN`.
3. In Hostpanel open Settings, Plugin Manager, Install Plugin and upload the ZIP. Restart from the banner.
4. Open Integrations, the Enom card, enter the account id and the API token, keep test mode on first, save and enable.

The host must run Hostpanel.Sdk 3.6 or later.

## Development

```bash
dotnet restore Innovayse.Hostpanel.Plugins.Enom.sln
dotnet build Innovayse.Hostpanel.Plugins.Enom.sln -c Release
dotnet test Innovayse.Hostpanel.Plugins.Enom.sln -c Release
```

The tests run against a stateful fake Enom behind the HTTP boundary, so they need no network and no credentials. They run the
SDK's `RegistrarContract` checks (every retry, every read, the unknown domain, the connection test and the secrets), the
refusals and limits above, what a failure reveals, the layer rules, and that `plugin.json` reads as the SDK manifest and agrees
with the code.

Layout:

```
src/Innovayse.Hostpanel.Plugins.Enom/
  Domain/            domain names, dates, phone numbers, failure classification, the typed exception, value records
  Application/       EnomRegistrar (the entry point), one operations class per area, Interfaces/ (the ports)
  Infrastructure/    the transport, the XML reader, one client per port, Configuration/ (endpoints, parameter and element names)
  plugin.json        the manifest shipped in the package
  assets/icon.svg    the plugin icon named by "icon" in plugin.json
screenshots/         the cover and the screenshots the marketplace shows (WebP, 1600 by 1000), shipped in the package
design/              the editable SVG sources of the images (not packaged)
tests/Innovayse.Hostpanel.Plugins.Enom.Tests/   mirrors src/, plus Architecture/ and Support/
rules/               the house rules for this repository (start with rules/README.md)
.github/workflows/   ci.yml, release.yml
```

See `CONTRIBUTING.md` and `rules/`. In short: XML documentation on every type and member including private ones and tests,
braces on every block, one type per file, closed value sets are enums, and a secret is never logged or put in an exception message.

## Signing and release

The package is signed with an Ed25519 key that belongs to Innovayse. The private key exists only as a secret of the protected
`release` environment of this repository; it is never in the repository, in a log or on a branch workflow.

1. Raise `<Version>` in `src/Innovayse.Hostpanel.Plugins.Enom/Innovayse.Hostpanel.Plugins.Enom.csproj` and `version` in
   `plugin.json` to the same number, and add a `CHANGELOG.md` section headed `## [X.Y.Z]` with at least 10 characters of notes.
2. Merge to `main` once `ci.yml` (build with warnings as errors, tests, package check) is green.
3. Create the tag `vX.Y.Z` on the merged commit and push it. `release.yml` checks that the tag, the project version and the
   manifest version agree, builds and tests, then waits for a reviewer to approve the `release` environment.
4. After approval it stages exactly `Innovayse.Hostpanel.Plugins.Enom.dll`, `plugin.json`, `CHANGELOG.md`, `assets/icon.svg` and
   the `screenshots/` images, signs the folder with the Hostpanel `PluginSigner`, zips it as `hostpanel-enom-X.Y.Z.zip` and
   publishes a GitHub release with the zip and its SHA-256.
5. The `publish` job uploads that same zip to the plugin marketplace (`POST /v1/plugins/enom/versions`).

One-time setup by the repository owner is the same as for every Innovayse plugin: the `release` environment with required
reviewers, the secrets `PLUGIN_SIGNING_KEY`, `PLUGIN_SIGNING_KEY_ID` and `HOSTPANEL_PLUGINS_API_KEY`, the variables
`HOSTPANEL_SIGNER_REF` and `HOSTPANEL_PLUGINS_API_URL`, and the plugin id `enom` registered under the official publisher.
The pipeline cannot run until `Hostpanel.Sdk` 3.6.0 is on nuget.org.

## Assumptions to verify in the test environment

The behaviour below follows Enom's published API reference and has been tested only against canned answers. The reference
shows sample answers only for success, so these are the parts to confirm with a test account before going live:

- Error answers carry Enom's six digit codes in `ResponseNumber` elements, laid out as the reference's list of API error codes
  describes (system digit, error digits, parameter digits), and carry `ErrCount` and `Done` like every answer. The
  classification of a refusal (domain not held, bad credentials, no funds, rejected nameserver, contact, record or
  authorization code, policy) rests on that layout. An answer the rules do not recognise throws, so a wrong guess fails safe.
- The contact answer writes the registrant fields behind the prefix `Registrant`, as the WHOIS answer does (`RegistrantFName`,
  `RegistrantLName`, `RegistrantEmailAddress`); the plugin also accepts them without the prefix.
- The auto renew flag is read from `auto-renew`, as the shown answer writes it, or from `RenewName`, as the field list does.
- Dates carry no time zone and are read as UTC; the one day tolerance of the renewal check covers a mismatch between commands.
- A domain registered at the test environment answers `GetDomainInfo` with the registration status `Registered` at once. Orders
  that wait for the registrant's consent answer `Order Pending` and are reported as needing polling.
- A new privacy subscription is switched on by `PurchaseServices` without a further `EnableServices`.
- Enom's host records accept the types A, AAAA, CNAME, MX and TXT written through `SetHosts`, and keep URL, FRAME and MXE
  records the plugin writes back untouched.
- The API token is the `pw` parameter, and the account's IP allow list contains the panel's address.

## Brand assets

The plugin icon, `src/Innovayse.Hostpanel.Plugins.Enom/assets/icon.svg`, is the official Enom logo as published in the header
of enom.com (`wp-content/uploads/2022/11/Logo-NEW.svg`): its shapes and colours are unaltered, and only an accessible role and
title were added. The logo includes the name of Enom's parent company because that is how Enom publishes it. The cover and
the screenshots in `screenshots/` are built from it (sources in `design/`) and show only generic example data. The Enom name and
logo belong to their owners, are used to identify the integration only, and are not covered by the license of this repository.

## Reporting vulnerabilities

Report vulnerabilities privately to Innovayse; do not open a public issue with credentials in it.
