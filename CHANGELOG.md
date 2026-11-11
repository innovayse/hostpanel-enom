# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.0.0]

The first release; the version in `plugin.json` and the project is 1.0.0, and the release tag is `v1.0.0`.

### Added

- Enom registrar plugin built on `Hostpanel.Sdk` 3.6.0, the first SDK with the registrar contract, manifest version 2.
- Every operation of `IRegistrarOperationsPlugin`: availability, registration, transfer in, renewal, the check of a pending order, cancelling a transfer, preparing an outgoing transfer, nameservers, auto renewal, WHOIS privacy, the registrar lock, the registrant contact, DNS records and the connection test. Each retry is read against Enom's own state first, so a repeat after a lost answer ends in the same state.
- The optional interfaces Enom supports: e-mail forwarding (`IRegistrarEmailForwardingPlugin`), the DNS management switch (`IRegistrarDnsManagementPlugin`) and the WHOIS lookup (`IRegistrarWhoisPlugin`), with the matching capabilities in `plugin.json`.
- The authorization code and the price list answer not supported: Enom mails the code instead of revealing it, and prices every top level domain separately.
- The credentials travel in Enom's query string, so the request address is never logged and never put in an exception, an exception of the HTTP client is replaced by one that names the command and the fault, and the address is chosen from the connection's test mode alone.
- Answers are read as XML with DTD processing prohibited and a size cap. A refusal is decided from Enom's numeric response numbers and registry codes, never from its text; anything the plugin does not recognise, and every temporary fault, throws.
- Typed settings (account id, API token as a secret, test mode) with English, Russian and Armenian texts.
- Tests over a stateful fake Enom behind the HTTP boundary, the SDK's `RegistrarContract` checks, a layer architecture test, manifest, listing and release metadata tests, the house rules in `rules/`, `ci.yml` and a signed `release.yml`.
- Marketplace listing: the official Enom logo as the plugin icon, a cover and two screenshots at 1600 by 1000, with their editable sources in `design/`.
