# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.4.0] - 2026-12-03

### Added

- The domain list. The plugin implements the SDK's optional `IRegistrarDomainListPlugin` (capability `registrarDomainList`), so an operator can import the domains an Enom account already holds. It reads Enom's `GetDomains` list 100 domains at a time and hands the host the position of the next page as the cursor, so nothing is kept between calls; following the cursor to the end returns every domain once, with its expiry. A name the plugin cannot address (a punycode label) is left out instead of failing the import. A cursor the plugin did not hand out is refused before Enom is asked, and a list that does not move forward throws instead of looping.

### Changed

- The plugin is built on `Hostpanel.Sdk` 3.19.0 from nuget.org, pinned to exactly that version, and the manifest now states `sdkPackageVersion` `3.19.0`. `minHostVersion` is now 0.12.0, the first host that ships that SDK.
- The rule files name this plugin instead of the placeholder `<Name>`.

### Notes for operators

- The account id setting is `account_id` (it was `account_name` before 1.0.1). A value saved under the old key is not read: the host builds the connection from the keys the manifest declares by role, so an operator who saved the account id under `account_name` enters it once more under Account ID. Nothing else about the saved settings changes.
- Test mode is still on until it is switched off. The help text of the setting and the status on the Integrations page say so, and the status shows a warning while it is on.
- Not offered, and why (see the README): the retail price list, the job title of an organization contact and the shared domain name and contact helpers need members the SDK does not have; child nameservers, DNSSEC, restore from redemption, longer price periods, URL and frame forwarding, TTLs, NS and SRV records, IDN names and privacy inside a transfer order need answers Enom's reference does not document.

## [1.3.2] - 2026-11-25

### Fixed

- `minHostVersion` is now 0.10.0, the first host that ships `Hostpanel.Sdk` 3.11.0, so the marketplace accepts the
  package and an older host is not offered a plugin it cannot load.

## [1.3.1] - 2026-11-25

### Changed

- The listing icon is now the brand's official square app icon instead of a wide wordmark, so it stays readable at
  small sizes and on dark backgrounds.

## [1.3.0] - 2026-11-21

### Added

- Extended attributes. A registration or a transfer in with extended attributes now reads the fields Enom lists for the top level domain (`GetExtAttributes`; an order without attributes does not ask) and sends the values the host gave as parameters named by the attribute as Enom lists it, so domains such as `.us` and `.ca` can be ordered. An order that leaves out a required attribute, names one Enom does not list, names one twice in different case or gives a value outside the options is refused as an invalid contact before anything is bought. The values never reach a log line.
- Role contacts. A registration or a transfer in sends the technical, administrative and billing contacts the host gave (Enom's `Tech`, `Admin` and `AuxBilling`), and sends the registrant in a role the host gave none for, as the host's contract says. A role contact Enom cannot take is refused before anything is bought.
- A name that is already registered is now reported with the reason registered.

### Changed

- A contact change that carries role contacts or extended attributes is refused as an invalid contact instead of being applied in part: the plugin sends one contact type a call and cannot read the held role contacts back to find a repeat.
- A transfer in does not send the years or the consent of the host, because Enom's transfer order has no field for them. A test pins it.
- `minHostVersion` is now 0.8.0, the first host that sends extended attributes and role contacts.

## [1.2.0] - 2026-11-21

### Changed

- The plugin is built on `Hostpanel.Sdk` 3.11.0, pinned to exactly that version. The settings in `plugin.json` now declare their `connectionRole`: `account_id` is the account name, `api_key` the API key and `test_mode` the test mode, so the host builds the connection from the saved settings by role and not by the name of the setting. A test pins the roles. `minHostVersion` is unchanged: the roles only add information, so the plugin keeps loading on every host it loaded on before.

## [1.1.0] - 2026-11-20

### Added

- The optional `IPluginStatus`: the Integrations page shows the connection test run with the saved settings. A live account that works is healthy, test mode that works is degraded with a sentence saying that nothing is really registered, and missing, refused or unreachable settings are unavailable. The detail never carries the account id, the token or a word Enom wrote.
- `EnomConfigKeys` holds the keys of the three settings once.

### Changed

- The help of the test mode setting says in English, Russian and Armenian that the switch stays on until it is turned off and that nothing is really registered while it is on. The default stays on, because a live account is never used by accident.
- The manifest description and the README say that Enom rewrites a DNS zone as a whole, so a record change made elsewhere between the read and the write can be lost. Enom has no command that changes one record.
- The plugin is built on `Hostpanel.Sdk` 3.10.0, pinned to exactly that version. `sdkVersion` in `plugin.json` stays `1.0`, the one value the host supports.
- `rules/plugin.md` names this plugin instead of the `<Name>` placeholder.
- The account id setting is declared as `account_id`, the key the host already stores for eNom (it was `account_name`), so an id an operator saved in the host carries over. The plugin id and the `api_key` key are unchanged. The host builds the connection from the keys declared in `plugin.json`, so a value saved under the old key `account_name` is no longer part of it, and the status check reads `account_id` only. An operator who saved the account id under the old key enters it once more under Account ID.

## [1.0.1] - 2026-11-12

### Changed

- The plugin is built on `Hostpanel.Sdk` 3.7.0, pinned to exactly that version.
- The mask printed in place of a secret is the SDK's `SecretMask.Text`; the local `EnomMask` is removed.
- The bounded send, the bounded read of the body, the timeout and the check of the final host are the SDK's
  `PluginHttp`. The hand written copies in `EnomTransport` are removed, and a fault of `PluginHttp` is mapped to the
  plugin's own `EnomApiException` in one place. The timeout now bounds the send and the read of the body each, not the
  two together, and a redirected answer carries no HTTP status. A test runs
  `PluginHttpContract.AssertRedirectIsNotFollowedAsync`.
- The check of a pending transfer order names its unknown state once: a complete order for a domain the account does
  not hold and a status the plugin does not know share one default arm of the status switch, with the reason written
  there. Both still throw as an unknown state, and a test now pins the fault of each.
- Two comments, the summary of the transport and a note in the XML parser, are wrapped to the full line width.

## [1.0.0]

The first release; the version in `plugin.json` and the project is 1.0.0, and the release tag is `v1.0.0`.

### Added

- Enom registrar plugin built on `Hostpanel.Sdk` 3.6.0, the first SDK with the registrar contract, manifest version 2.
- Every operation of `IRegistrarOperationsPlugin`: availability, registration, transfer in, renewal, the check of a pending order, cancelling a transfer, preparing an outgoing transfer, nameservers, auto renewal, WHOIS privacy, the registrar lock, the registrant contact, DNS records and the connection test. Each retry is read against Enom's own state first, so a repeat after a lost answer ends in the same state.
- The optional interface Enom supports in full: e-mail forwarding (`IRegistrarEmailForwardingPlugin`), with the matching capability in `plugin.json`. The DNS management switch and the WHOIS lookup are not implemented, because Enom cannot switch its DNS hosting off and answers WHOIS for the domains of the account only.
- The price list, read with `PE_GetDomainPricing`: what the account pays for a registration, a transfer in and a renewal of every top level domain, for the one year period. The authorization code answers not supported: Enom mails the code instead of revealing it.
- The credentials travel in the body of a POST request, never in the address; whatever the HTTP client or the host's pipeline throws is replaced by one exception that names the command and the fault, and the address is chosen from the connection's test mode alone.
- Registration and transfer read the account before they judge the input, so a repeat is already applied whatever the host now sends; a registration Enom still processes is found and keeps polling; a repeat never buys privacy.
- A contact with an organization is refused as an invalid contact before Enom is asked.
- Answers are read as XML with DTD processing prohibited and a size cap. A refusal is decided from Enom's numeric response numbers and registry codes, never from its text; anything the plugin does not recognise, and every temporary fault, throws.
- The answer is read with the headers first: a declared length above 8 MiB is refused unread, and a body without a length is abandoned at 8 MiB. An answer whose final address is not https on the host that was called, for instance after a redirect, is refused without its body being read. Every call has a fixed 30 second limit on an injected clock; running out of it is a timeout, a cancellation by the caller stays a cancellation, and an HTTP 429 and an HTTP 5xx are faults of their own.
- An answer with several response numbers is a final refusal only when every number is recognised; one that is not makes it throw. A transfer order that says complete while the account does not hold the domain throws as an unknown state.
- Typed settings (account id, API token as a secret, test mode) with English, Russian and Armenian texts.
- Tests over a stateful fake Enom behind the HTTP boundary, the SDK's `RegistrarContract` checks, a layer architecture test, manifest, listing and release metadata tests, the house rules in `rules/`, `ci.yml` and a signed `release.yml`.
- Marketplace listing: the official Enom logo as the plugin icon, a cover and two screenshots at 1600 by 1000, with their editable sources in `design/`.
