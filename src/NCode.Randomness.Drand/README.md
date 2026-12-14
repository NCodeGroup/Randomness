<!-- template:package-header -->
# NCode.Randomness.Drand

[![CI](https://github.com/NCodeGroup/Randomness/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/NCodeGroup/Randomness/actions/workflows/ci.yml?query=branch%3Amain) [![Target framework](https://img.shields.io/badge/dynamic/xml?url=https%3A%2F%2Fraw.githubusercontent.com%2FNCodeGroup%2FRandomness%2Fmain%2Fsrc%2FNCode.Randomness.Drand%2FNCode.Randomness.Drand.csproj&query=%2F%2FTargetFramework%20%7C%20%2F%2FTargetFrameworks&label=target&logo=dotnet&color=512BD4)](https://www.nuget.org/packages/NCode.Randomness.Drand#supportedframeworks-body-tab) [![Documentation](https://img.shields.io/badge/docs-randomness.ncode.io-512BD4)](https://randomness.ncode.io/) [![License](https://img.shields.io/github/license/NCodeGroup/Randomness)](https://github.com/NCodeGroup/Randomness/blob/main/LICENSE.txt)
<!-- /template:package-header -->

The [drand](https://drand.love/) adapter for NCode.Randomness. drand is a distributed randomness beacon run by the
League of Entropy, a group of independent organizations that jointly sign each round with a BLS12-381 threshold
signature. This package fetches rounds of two of drand's chains, each a beacon of its own: the quicknet chain, which
publishes a round every 3 seconds, registered as the beacon `drand`, and drand's default chain, which publishes a
round every 30 seconds, registered as the beacon `drand-default`. It verifies each round before any byte is used:

- every document's text is well-formed Unicode before any member is read;
- the round's signature is a point of the chain's signature group, G1 for quicknet and G2 for the default chain,
  other than the identity;
- the signature verifies against the chain's group public key, pinned in `DrandDefaults.PublicKey` for quicknet and
  in `DrandDefaultChain.PublicKey` for the default chain, so no server or mirror can substitute another key;
- when the response carries a `randomness` member, it is the SHA-256 hash of the signature;
- the response answers the round that was asked for.

For quicknet, the pairing `e(signature, g2)` must equal `e(H(message), key)`, where the message is the SHA-256 hash of
the round number as 8 big-endian bytes and `H` is the hash to curve of RFC 9380, `BLS12381G1_XMD:SHA-256_SSWU_RO_`,
with the domain separation tag `BLS_SIG_BLS12381G1_XMD:SHA-256_SSWU_RO_NUL_`. The section on the default chain below
describes its check.

Each chain's hash, group public key, genesis time and period are constants, in `DrandDefaults` for quicknet and in
`DrandDefaultChain` for the default chain, and no chain info document is fetched. Other members of a round that the
chain does not sign are ignored. drand's `evmnet` chain is not supported: it signs on the BN254 curve, for which .NET
has no maintained managed library with a pairing.

The randomness is the 32-byte SHA-256 hash of the round's signature. The beacon's pulse carries the beacon's name, the
chain hash as its chain, the round number as its round, the signature in lowercase hex as its identifier, and the
time the round is due: the genesis time plus the period, 3 or 30 seconds, for each round before it. Rounds start at 1,
so a round below 1 is reported as not found.

## Installation

```shell
dotnet add package NCode.Randomness.Drand
```

The package depends on NCode.Randomness, so adding it brings the generator too. It targets `net10.0`.

## Registration

`AddDrandBeacon()` registers the drand beacon:

<!-- snippet: DrandRegistration -->
```cs
var configuration = builder.Configuration;
var randomness = configuration.GetSection(RandomnessOptions.SectionName);
var drand = configuration.GetSection(DrandBeaconOptions.SectionName);
builder.Services.AddRandomness(randomness).AddDrandBeacon(drand);
```
<!-- endSnippet -->

Settings bind from `RandomnessBeacons:Drand`: `BaseAddress` (default `https://api.drand.sh/`), the relay asked first;
`Mirrors`, the relays asked after it, in order (unset by default, which stands for `DrandDefaults.Mirrors`:
`https://api2.drand.sh/`, `https://api3.drand.sh/` and `https://drand.cloudflare.com/`; a list replaces them, and an
empty one, `"Mirrors": []`, asks `BaseAddress` alone); and `MaxResponseBytes` (default 16 KiB; a round is about 200
bytes). Each relay is an `https` address ending in `/`, with no user info, query or fragment, and a relay listed twice,
or equal to `BaseAddress`, is asked once.

The beacon asks the relays one at a time, in order, and returns the first round that verifies: a relay that is down,
slow, lagging or serving data that fails verification costs one attempt, and the next relay is asked. Because every
round is verified against the pinned group public key, a relay can withhold rounds but never forge one. When no relay
serves the round, the beacon reports `InvalidPulse` when a relay served data that fails verification, naming that
relay, `PulseNotFound` when every relay answered that a round asked by number isn't published yet, and `Unavailable`
otherwise. Requests use a named `HttpClient`, `DrandDefaults.HttpClientName`, which gives each relay one attempt of 5
seconds and a circuit breaker of its own; add a proxy or other handlers to it with
`services.AddHttpClient(DrandDefaults.HttpClientName)`.
[ADR-1021](https://github.com/NCodeGroup/Randomness/blob/main/docs/decisions/1021-drand-relays-are-tried-in-order-and-any-answer-short-of-a-verified-round-moves-to-the-next.md)
records the failover.

## The default chain

`AddDrandDefaultChainBeacon()` registers the beacon `drand-default`, which follows drand's default chain, whose hash
is `DrandDefaultChain.ChainHash`, beside the beacon `drand` or on its own. Its overloads take the same options as
`AddDrandBeacon()`'s: both beacons read the `RandomnessBeacons:Drand` settings and ask the same relays through the
same named client, and registering both with one section, such as
`builder.Services.AddRandomness(randomness).AddDrandBeacon(drand).AddDrandDefaultChainBeacon(drand)`, binds it once.

The default chain's rounds are chained: each round's signature is a point of G2 over the SHA-256 hash of the previous
round's signature followed by the round number as 8 big-endian bytes, and the round's document carries that previous
signature as `previous_signature`, or for round 1 the chain's 32-byte group hash. The pairing `e(g1, signature)` must
equal `e(key, H(message))`, where `H` is the hash to curve of RFC 9380, `BLS12381G2_XMD:SHA-256_SSWU_RO_`, with the
domain separation tag `BLS_SIG_BLS12381G2_XMD:SHA-256_SSWU_RO_NUL_`. The beacon doesn't fetch the previous round: the
signature binds the round to its previous signature, and only the network's key can make it. A pulse of the default
chain carries the beacon name `drand-default` and the default chain's hash, so a published draw names one chain.
[ADR-1020](https://github.com/NCodeGroup/Randomness/blob/main/docs/decisions/1020-drands-default-chain-is-a-beacon-of-its-own-beside-quicknet-and-evmnet-is-left-out.md)
records the choice.

## Verifying saved documents

`DrandRoundVerifier` makes the same checks without the network, on a round a caller supplies as the UTF-8 JSON the
API serves at `<chain hash>/public/<round>`. Its parameterless constructor pins the quicknet chain, as the beacon
`drand` does, and `new DrandRoundVerifier(chainHash)` pins the chain a hash names, such as a published pulse's
`Chain`: `DrandDefaults.ChainHash` or `DrandDefaultChain.ChainHash`, compared ignoring case; any other hash throws
`ArgumentException`. The round is the only document it needs, and the verifier returns the pulse the chain's beacon
returns for that round, or throws a `BeaconException` with `InvalidPulse`. Pass the pulse to `VerifiableRandom.Create`
to recompute a published draw, as
[docs/draws.md](https://github.com/NCodeGroup/Randomness/blob/main/docs/draws.md) describes:

<!-- snippet: DrandVerify -->
```cs
var pulse = new DrandRoundVerifier().Verify(roundJson);
using var draw = VerifiableRandom.Create(pulse, "example-raffle-2026-11-25");
```
<!-- endSnippet -->

## Rounds by time

drand's rounds are due on a fixed schedule: quicknet's round 1 at `DrandDefaults.GenesisTime`, and each later round
`DrandDefaults.Period` seconds after the one before. `DrandRounds.RoundAt(time)` gives the round due at a time, the
last one due at or before it, and `DrandRounds.TimeOf(round)` the time a round is due, which is its pulse's
`Timestamp`. A draw can commit to a time and fetch its round as any round by number, such as with
`IVerifiableRandomFactory.CreateAsync("drand", DrandRounds.RoundAt(time), context, cancellationToken)`; until drand
publishes the round, the fetch reports `PulseNotFound`. A time before genesis throws `ArgumentOutOfRangeException`.
`DrandRounds.RoundAt(chainHash, time)` and `DrandRounds.TimeOf(chainHash, round)` do the same for the chain a hash
names, such as `DrandDefaultChain.ChainHash`, whose rounds are due every 30 seconds from
`DrandDefaultChain.GenesisTime`, and throw `ArgumentException` for a hash the package doesn't pin.
[Run a public draw](https://randomness.ncode.io/guides/run-a-public-draw/) shows it, and
[ADR-1022](https://github.com/NCodeGroup/Randomness/blob/main/docs/decisions/1022-the-drand-round-due-at-a-time-is-computed-by-the-drand-package-and-the-core-gains-no-lookup-by-time.md)
records the choice.

## BLS12-381

The pairing arithmetic comes from the managed `Neo.Cryptography.BLS12_381` library, so the package has no native
dependency and runs wherever .NET does. That library does not hash to the curve, so the adapter implements the RFC 9380
hashes to G1 and to G2 itself, and its tests pin them to the RFC's test vectors and to rounds drand served. Verifying
one quicknet round takes about 0.15 seconds.
[ADR-1010](https://github.com/NCodeGroup/Randomness/blob/main/docs/decisions/1010-drand-rounds-are-verified-against-the-pinned-quicknet-key-with-a-managed-bls12-381-library.md)
records the choice.

## Learn more

- [Add beacons](https://randomness.ncode.io/guides/add-beacons/): register the drand beacon next to the others
- [Check a draw](https://randomness.ncode.io/guides/check-a-draw/): recompute a published draw from saved documents
- [Beacon reference](https://randomness.ncode.io/reference/beacons/): what each beacon publishes and how it is verified
- [Configuration reference](https://randomness.ncode.io/reference/configuration/): every setting, including `RandomnessBeacons:Drand`
- [Publish with trimming or native AOT](https://randomness.ncode.io/guides/publish-with-native-aot/): the package is trim and AOT compatible, and a smoke application published with `PublishAot` proves it
- [Documentation site](https://randomness.ncode.io/)
- [Reproducible draws](https://github.com/NCodeGroup/Randomness/blob/main/docs/draws.md): the procedure and the exact algorithm
- [Changelog](https://github.com/NCodeGroup/Randomness/blob/main/CHANGELOG.md)
