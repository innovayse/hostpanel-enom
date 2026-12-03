# Hostpanel Enom plugin

[Hostpanel](https://github.com/innovayse/hostpanel) |
[Documentation](https://hostpanel.innovayse.com/docs/) |
[Enom on the plugin marketplace](https://plugins-hostpanel.innovayse.com/plugins/enom) |
[Discord](https://discord.gg/NfqTkyTgD)

A domain registrar plugin for [Hostpanel](https://github.com/innovayse/hostpanel), published by Innovayse. It sells and
manages domains through an Enom reseller account: registration, transfers in and out, renewal, nameservers, contacts,
DNS records, e-mail forwarding, WHOIS privacy and the price list. It is an external plugin: a separate .NET class library
that references only the published `Hostpanel.Sdk` package.

- Plugin id: `enom`, type `Registrar`, manifest version 2.
- SDK: `Hostpanel.Sdk` **3.19.0**, pinned in `Directory.Packages.props`.
- Target: `net8.0`.
- License: proprietary, all rights reserved by Innovayse (see `LICENSE`).

## What it does

One plugin serves one Enom reseller account. The account arrives with every call, and the plugin keeps no state between calls.
Every operation reads Enom's own state before it changes anything, so a retry after a lost answer ends in the same state and
answers a success.

| Host operation | Enom command | Notes |
|---|---|---|
| Check availability | `Check` (version 2) | A registered name carries the reason registered. A premium name or a name in an early access period is not available, because the plugin sells at the ordinary price only. |
| Register | `GetDomainInfo`, `GetRegistrationStatus`, `Check`, `GetExtAttributes`, `Purchase` | The account is read before the input is judged: a domain it already holds, or a registration Enom still processes (then the order needs polling), is already applied with the same reference whatever years or contact the host now sends, and is not bought again. A repeat never buys privacy. Never queued (`AllowQueuing=0`), locked, nameservers as sent or Enom's own. Privacy, when asked for, is bought for the registered domain right after the first purchase; if Enom refuses it the call throws with the kind of the refusal, and a retry finds the domain, so privacy is then switched on with the privacy operation. |
| Transfer in | `GetDomainInfo`, `TP_GetOrdersByDomain`, `GetExtAttributes`, `TP_CreateOrder` (auto verification) | The account is read before the input is judged: an order under way or complete, or the domain already held, is already applied whatever code or contact the host now sends. The order answers that it needs polling. The order has no field for the years or the consent of the host, so neither is sent. |
| Extended attributes | `GetExtAttributes`, then `Purchase` or `TP_CreateOrder` | The fields Enom lists for the top level domain are read first. The attributes are read only when the host gave some; an order without any is sent as it always was. The values the host gave go in as parameters named by the attribute as Enom lists it, whatever case the host wrote. Two host names that match the same attribute, a missing required attribute, an attribute Enom does not list and a value outside the options are refused as an invalid contact before anything is bought, so an order the plugin cannot complete correctly is never placed. |
| Role contacts | `Purchase`, `TP_CreateOrder` | The technical, administrative and billing (`AuxBilling`) contacts the host gave are sent beside the registrant, and a role without a contact is sent as the registrant, as the host's contract says. A contact change with role contacts is refused, see the limits. |
| Check a pending order | `GetDomainInfo`, `TP_GetOrdersByDomain` | Active once the account holds the domain; a failed or cancelled order is a refusal, not an endless poll. |
| Cancel a transfer | `TP_GetOrdersByDomain`, `TP_CancelOrder` | The latest order decides: already off is already applied, complete is refused. |
| Prepare an outgoing transfer | `GetRegLock`, `SetRegLock`, `SynchAuthInfo` | Unlocks the domain and has Enom mail a new authorization code to the registrant, on every call. Enom has no command that tells whether a code was mailed or which is valid, so a repeat mails another and the earlier code stops working; only the latest mail counts. |
| Read the authorization code | none | Not supported: Enom mails the code and never reveals it. |
| Renew | `GetDomainInfo`, `Extend` | Already applied when Enom's expiry is at or past the host's expiry plus the years, with one day of tolerance because Enom's dates carry no time zone. |
| Nameservers | `GetDNS`, `ModifyNS` | The same list in the same order is already applied. |
| Auto renew, registrar lock | `GetRenew`/`SetRenew`, `GetRegLock`/`SetRegLock` | Read first, changed only when different. |
| WHOIS privacy | `GetContacts`, `PurchaseServices`, `EnableServices`, `DisableServices` | ID Protect is bought once (one year, set to renew), then switched on and off. |
| Contact | `GetContacts`, `Contacts` | Phone numbers must be international; the plugin converts them to `+code.number` and refuses a national number instead of guessing a country code. A contact with an organization is refused up front, see the limits. |
| DNS records | `GetDNS`, `GetHosts`, `SetHosts` | Only for a domain on Enom's nameservers, otherwise not supported. Enom rewrites a zone at a time, so every change reads the zone and writes it back whole, keeping records of types the host has no name for. Records are found by type, host and value, never by id. NS and SRV records are not supported. A change made to the same zone between the read and the write is lost, see the limits. |
| E-mail forwarding | `GetForwarding`, `Forwarding`, `EnableServices`, `DisableServices` | Only for a domain on Enom's nameservers. Enom rewrites the list of rules at a time. |
| Price list | `PE_GetDomainPricing` | What the account pays for a registration, a transfer in and a renewal of every top level domain, for the one year period, in US dollars. A product Enom does not sell is missing from the entry. |
| Domain list | `GetDomains` | The optional `IRegistrarDomainListPlugin`, for importing the domains the account holds. One page is 100 domains (the most Enom allows); the cursor is the position in Enom's own list, so the plugin keeps no state. A name the plugin cannot address (a punycode label) is left out. |
| Connection test | `GetBalance` | Answers instead of throwing; reports the number of domains. |
| Status | `GetBalance` | The optional `IPluginStatus`: the connection test run with the saved settings, shown on the Integrations page. Healthy for a live account that works, degraded while test mode is on (nothing is really registered), unavailable when the settings are missing, refused or Enom cannot be reached. |

Optional interfaces implemented: `IRegistrarEmailForwardingPlugin` and `IRegistrarDomainListPlugin`, each with the matching capability in `plugin.json`, and `IPluginStatus`, which has no capability entry.

Optional interfaces not implemented, so the host answers not supported:

- `IRegistrarDnsManagementPlugin`: Enom has no switch that turns its DNS hosting off. A domain leaves Enom's zone only by
  naming other nameservers, which the nameserver operation does, so an off switch would be half true.
- `IRegistrarWhoisPlugin`: Enom's `GetWhoisContact` is documented for domains of the calling account only, and the contract
  asks for a lookup of any name.
- `IRegistrarBalancePlugin`: the reference of `GetBalance` shows `Balance` and `AvailableBalance` as formatted text and names no
  currency, and the contract needs an ISO currency code.
- `IRegistrarRestorePlugin`: `Extend_RGP` is documented and charges the redemption and the renewal fee, but Enom documents no
  way to see that a restore is under way (it takes at least three hours at the registry, and `GetDomainInfo` shows no
  documented redemption status word), so a repeat after a lost answer could be charged twice. A restore is not offered.
- `IRegistrarChildNameserversPlugin`: `RegisterNameServer` and `DeleteNameServer` take one address, the contract gives a list
  of IPv4 and IPv6 addresses, `UpdateNameServer` needs the address the registry holds now, and no command that reads it back
  is documented (`CheckNSStatus` lists the addresses only as "details that vary"), so a repeat cannot be told from a first call.
- `IRegistrarDnssecPlugin`: `AddDnsSec`, `GetDnsSec` and `DeleteDnsSec` are documented with no sample answer, so the layout of
  several records in the read is not known, and the contract replaces the whole list, which needs that read to find what to delete.
- `IRegistrarSuggestionsPlugin`: not implemented yet.

Known limits:

- A transfer that asks for WHOIS privacy is refused: Enom sells privacy inside a transfer order at a price the plugin cannot
  read. Transfer first, then switch privacy on after the transfer completes.
- A contact with an organization is refused as an invalid contact before Enom is asked: Enom requires a job title with an
  organization, and the host's contact has none.
- A contact change that carries role contacts or extended attributes is refused as an invalid contact. Enom's contacts command takes one contact type a call, its reference does not list the fields of the held technical, administrative and billing contacts, and the plugin must not apply a change in part.
- A conditional extended attribute (marked 2 by Enom, required only for some values of another attribute) is not enforced as required; Enom refuses an order that lacks it.
- The authorization code of an outgoing transfer is mailed by Enom and never revealed; every call of the preparation mails a
  new one and invalidates the earlier code.
- Privacy that Enom refuses after a registration went through makes the registration call throw; the retry answers already
  applied without buying anything, and privacy is then switched on with the privacy operation.
- Enom rewrites a DNS zone as a whole. The plugin reads the zone and writes it back with the one change, so a change made to
  the same zone by someone else between the two calls is overwritten. Enom has no command that changes one record, so there is no safer route; the manifest description tells the admin.
- The TTL of a DNS record cannot be set or read through Enom's host record commands. Records are reported with a TTL of zero,
  which means that Enom did not say, not a cache time of zero seconds, and the plugin never sends a TTL to Enom, so a TTL
  the host asks for is not applied and a TTL of zero in a record the host sends back changes nothing.
- The price list holds the one year period only. `PE_GetDomainPricing` takes `UseQtyEngine` and `Years` for longer terms, but
  Enom does not document the element names of a multi-year answer or whether the figure is the total or a year's price, so
  the plugin does not guess.
- Names that need an IDN code (punycode labels) are refused. Enom wants the language code of the name (`IDNCode`, listed by
  `GetIDNCodes`) with a registration, and the contract carries no language for a name. A domain list leaves such names out.
- The price list holds what the account pays, the only price channel: Enom's retail price (`registerprice`, `renewprice`,
  `transferprice`) cannot be handed to the host, because `RegistrarTldPricing` of SDK 3.19.0 has no retail channel, and the
  reseller margin (`PE_SetPricing`) is a setting of the Enom account, not an operation of the host's registrar contract.
- URL and frame forwarding records cannot be created: the contract's DNS record types have no URL or frame type. Records of
  those types in the zone are kept on a write back.
- NS and SRV records are not host records at Enom (a delegation is the nameserver operation, and SRV records are a separate
  command whose answer layout the reference does not show), and `SetHosts` takes no TTL.
- WHOIS privacy is not bought inside a transfer order, because the order's price cannot be read; the host switches privacy on
  after the transfer.
- A contact with an organization needs the job title of its holder, and `RegistrarContact` of SDK 3.19.0 has no such field;
  the plugin does not invent one for a registry record.
- The shared helpers for domain names and for contact and phone validation do not exist in SDK 3.19.0, so the plugin keeps
  its own copies. The bounded HTTP is the SDK's `PluginHttp`.
- Mail hosting and sub accounts are not sold through the panel and are not offered.

## Settings

Configured on the Integrations page after installing the plugin. The host builds the registrar connection of every call from them.

| Key | Type | Required | Meaning |
|---|---|---|---|
| `account_id` | text | yes | The login id of the Enom reseller account. |
| `api_key` | secret | yes | The API token of the same account. Stored encrypted by the host and never logged. |
| `test_mode` | switch, on by default | no | Sends every call to Enom's test environment (`resellertest.enom.com`), where nothing is really registered. It stays on until you switch it off, so switch it off with live credentials before you sell domains; the status on the Integrations page shows a warning while it is on. |

The host builds the `RegistrarConnection` from the saved settings by the `connectionRole` each setting declares in
`plugin.json` (SDK 3.11.0 and later), whatever the setting is called:

- `account_id` (role `accountName`) sets the connection member `AccountName`: the login id of the reseller account.
- `api_key` (role `apiKey`) sets the connection member `ApiKey`: the API token of the same account. Stored encrypted.
- `test_mode` (role `testMode`) sets the connection member `TestMode`: use the test environment.

The address of the API is never a setting. The credentials travel in every request, so the plugin sends them only to
`reseller.enom.com` or `resellertest.enom.com`, chosen by the test mode. Enom also requires the address of the panel in the
account's list of allowed IP addresses (for the test environment, in the test account's own list).

## Security

- The login and the token travel in the body of a POST request, never in the address, so the address of a request holds
  nothing secret and the logs of the host's HTTP client cannot reveal them. They are never logged and never put in an
  exception, and whatever the HTTP client or the host's pipeline throws is replaced by one exception that names the command
  and the fault only. The connection test answers instead of throwing.
- Answers are XML read with DTD processing prohibited, no resolver and a size cap. The body is capped in bytes before
  it is parsed: the plugin reads the headers first, refuses a declared length above 8 MiB without reading a byte of
  the body, and abandons a body that does not declare its length as soon as it passes 8 MiB.
- An answer is read only when its final address is https on the host that was called. The host's HTTP client may follow
  a redirect, so the plugin checks where the answer came from before it reads the body, and refuses one that came
  from anywhere else.
- A call has 30 seconds from the request to the last byte of the answer; the clock is injected, so the tests drive it.
  A call that runs out of time throws as a timeout, while a cancellation by the caller stays a cancellation. An HTTP
  429 and an HTTP 5xx are faults of their own, apart from other statuses.
- A refusal is decided from Enom's numeric response numbers (by system, error and parameter digits) and registry return codes,
  never from Enom's text, which echoes what the caller sent. A temporary fault and every refusal the plugin does not recognise
  throw, so the host treats the operation as unfinished and retries it. When one answer carries several response numbers,
  every one of them must be recognised, or the answer throws.
- Secrets and contact details print masked: the account record, the contact, the transfer order and the forwarding rules
  override their printed form, and the tests check it.

## Install

1. Download the signed ZIP from the plugin page on the [plugin marketplace](https://plugins-hostpanel.innovayse.com/plugins/enom) and check it against the `.sha256` file.
2. Add the public key of the release to the host: `PluginSigning__OperatorKeys__0__KeyId` and
   `PluginSigning__OperatorKeys__0__PublicKey`. A package signed with an unknown key is refused with `PLUGIN_SIGNATURE_KEY_UNKNOWN`.
3. In Hostpanel open Settings, Plugin Manager, Install Plugin and upload the ZIP. Restart from the banner.
4. Open Integrations, the Enom card, enter the account id and the API token, keep test mode on first, save and enable.

The host must ship `Hostpanel.Sdk` 3.19 or later (Hostpanel 0.12.0, the `minHostVersion` of the manifest). The manifest declares `sdkVersion` `1.0`, the one value the host supports (the version of the manifest contract), and `sdkPackageVersion` `3.19.0`, the package the plugin is built on.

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
  assets/icon.png    the plugin icon named by "icon" in plugin.json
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
4. After approval it stages exactly `Innovayse.Hostpanel.Plugins.Enom.dll`, `plugin.json`, `CHANGELOG.md`, `assets/icon.png` and
   the `screenshots/` images, signs the folder with the Hostpanel `PluginSigner`, zips it as `hostpanel-enom-X.Y.Z.zip` and
   publishes a GitHub release with the zip and its SHA-256.
5. The `publish` job uploads that same zip to the plugin marketplace (`POST /v1/plugins/enom/versions`).

One-time setup by the repository owner is the same as for every Innovayse plugin: the `release` environment with required
reviewers, the secrets `PLUGIN_SIGNING_KEY`, `PLUGIN_SIGNING_KEY_ID` and `HOSTPANEL_PLUGINS_API_KEY`, the variables
`HOSTPANEL_SIGNER_REF` and `HOSTPANEL_PLUGINS_API_URL`, and the plugin id `enom` registered under the official publisher.

## Assumptions to verify in the test environment

The behaviour below follows Enom's published API reference and has been tested only against canned answers. The reference
shows sample answers only for success, so these are the parts to confirm with a test account before going live:

- Error answers carry Enom's six digit codes in `ResponseNumber` elements, laid out as the reference's list of API error codes
  describes (system digit, error digits, parameter digits), and carry `ErrCount` and `Done` like every answer. The
  classification of a refusal (domain not held, bad credentials, no funds, rejected nameserver, contact, record or
  authorization code, policy) rests on that layout. An answer the rules do not recognise throws, so a wrong guess fails safe.
- The contact answer writes the registrant fields behind the prefix `Registrant` (`RegistrantFirstName`,
  `RegistrantLastName`, `RegistrantEmailAddress`), as the reference's example of the answer shows.
- The auto renew flag is read from `auto-renew`, as the shown answer writes it, or from `RenewName`, as the field list does.
- Dates carry no time zone and are read as UTC; the one day tolerance of the renewal check covers a mismatch between commands.
- A domain registered at the test environment answers `GetDomainInfo` with the registration status `Registered` at once. Orders
  that wait for the registrant's consent answer `Order Pending` and are reported as needing polling.
- A new privacy subscription is switched on by `PurchaseServices` without a further `EnableServices`.
- Enom's host records accept the types A, AAAA, CNAME, MX and TXT written through `SetHosts`, and keep URL, FRAME and MXE
  records the plugin writes back untouched.
- `GetExtAttributes` answers `Attributes` with one `Attribute` for each field, each with `Name`, `Required` (1 required, 0 optional, 2 conditional) and `Options` with `Option` and `Value`, and `Purchase` and `TP_CreateOrder` take the value as a plain parameter named by `Name`, as the reference says for a purchase that skips the cart.
- `Tech`, `Admin` and `AuxBilling` replace `Registrant` in the contact parameter names of `Purchase` and `TP_CreateOrder` (`TechFirstName`, `AdminEmailAddress`); the plugin sends all three roles, so none is left to an Enom default.
- The API token is the `pw` parameter, and the account's IP allow list contains the panel's address.
- `interface.asp` takes a POST with a form body, the credentials and the other parameters included. Enom's reference
  writes the query string form only; the plugin sends the form because a query string ends up in logs of the host's HTTP
  client, and the billing integrations that are in common use send the same form.
- `GetRegistrationStatus` answers `Processing` for a registration the account has accepted and not finished, and either
  an error for a name outside the account or `Null`; the repeat of a registration relies on the first.
- `PE_GetDomainPricing` lists the price the account pays in the `resellerprice` elements of each top level domain, and the
  account is billed in US dollars; the reference does not name the currency.

## Brand assets

The plugin icon, `src/Innovayse.Hostpanel.Plugins.Enom/assets/icon.png`, is the official Enom app icon, the transparent
"/e" mark of enom.com, centred and unaltered on a white rounded square (256 by 256 pixels) so it stays readable on dark
backgrounds. A test checks that it is a square PNG. The cover and the screenshots in `screenshots/` are built from the
official logo as published in the header of enom.com (sources in `design/`; the logo includes the name of Enom's parent
company because that is how Enom publishes it) and show only generic example data. The Enom name and
logo belong to their owners, are used to identify the integration only, and are not covered by the license of this repository.

## Reporting vulnerabilities

Report vulnerabilities privately to Innovayse; do not open a public issue with credentials in it.
