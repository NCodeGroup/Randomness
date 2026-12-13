# 1021. drand relays are tried in order, and any answer short of a verified round moves to the next

- **Status:** Accepted
- **Date:** 2026-12-13
- **Deciders:** NCode Group maintainers

## Context

drand serves its chains from several relays: `https://api.drand.sh/`, `https://api2.drand.sh/`,
`https://api3.drand.sh/` and `https://drand.cloudflare.com/`. Every round is verified against a pinned key
([ADR-1010](1010-drand-rounds-are-verified-against-the-pinned-quicknet-key-with-a-managed-bls12-381-library.md),
[ADR-1020](1020-drands-default-chain-is-a-beacon-of-its-own-beside-quicknet-and-evmnet-is-left-out.md)), so a relay
can withhold or delay a round but never forge one. The beacon reads one relay, `DrandBeaconOptions.BaseAddress`,
through the named client `DrandDefaults.HttpClientName`, whose standard resilience handler makes up to three attempts
of 10 seconds within 25 seconds, under one pipeline for every address. The collector bounds each fetch by
`Randomness:FetchTimeout`, 30 seconds by default, and retries a beacon that failed with back-off
([ADR-1002](1002-beacons-are-adapters-collected-in-the-background-and-an-outage-degrades-never-fails.md)).

Read from the relays on 2026-12-13:

- Each answered a published quicknet round with `application/json`, and a chain it doesn't serve with 404.
- For a quicknet round 100 rounds ahead, the three `drand.sh` relays answered 425 with `Cache-Control: max-age=3`, and
  Cloudflare answered 404 with `max-age=292`, so a cache in front of a relay can answer 404 for a round for minutes
  after it is published.

drand's clients spread their requests (read 2026-12-13). The JavaScript client's `FastestNodeClient` times each base
URL every 5 minutes and sends each request to the fastest. The Go client's optimizing client orders its clients by
speed, races the two fastest for each round within 5 seconds, and moves one that fails to the back.

`Microsoft.Extensions.Http.Resilience` offers a standard hedging handler, in place of the standard resilience handler,
which sends further attempts to the endpoints of ordered or weighted routing groups, each with a circuit breaker and
an attempt timeout of its own
([Build resilient HTTP apps](https://learn.microsoft.com/dotnet/core/resilience/http-resilience), read 2026-12-13).

An experiment on 2026-12-13, with `Microsoft.Extensions.Configuration.Binder` and
`Microsoft.Extensions.Http.Resilience` at the versions `Directory.Packages.props` pins, bound
`["https://a/","https://b/"]` from JSON to properties of four kinds:

- A list or an array that its initializer fills keeps the initializer's items and appends the bound ones.
- A list or an array that is `null` gets exactly the bound items.
- JSON `[]` binds a `null` array to an empty array, and leaves a `null` `IList<Uri>` `null`.

The same experiment found that the standard resilience handler refuses `Retry.MaxRetryAttempts` below 1, accepts a
total request timeout equal to the attempt timeout, and takes `SelectPipelineByAuthority()`.

## Decision

The beacon asks the relays one at a time, in order, and returns the first round that verifies.

- **Settings.** `BaseAddress` keeps its meaning and its default: the relay asked first. `DrandBeaconOptions.Mirrors`,
  a `Uri[]?` that is `null` by default, lists the relays asked after it, in order. `null` stands for drand's other
  public relays, `DrandDefaults.Mirrors`: `https://api2.drand.sh/`, `https://api3.drand.sh/` and
  `https://drand.cloudflare.com/`. A list replaces them, and an empty one, `[]` in JSON or `Mirrors = []` in code,
  leaves `BaseAddress` alone. Each mirror passes the rule `BaseAddress` does, its failure naming
  `RandomnessBeacons:Drand:Mirrors:<index>`, and a relay listed twice, or equal to `BaseAddress`, is asked once, at
  its first place.
- **What moves to the next relay.** Any answer short of a verified round of the round asked: a network failure, a
  timeout, a request the resilience pipeline rejects, any status but 200, 404 and 425 included, another media type, a
  body over `MaxResponseBytes`, malformed JSON, and a round that fails verification or isn't the round asked for. Only
  the caller's cancellation stops the walk.
- **What the beacon reports when no relay serves the round.** `InvalidPulse` when a relay served data that fails
  verification, naming that relay; otherwise `PulseNotFound` when every relay answered 404 or 425 for a round asked by
  number; otherwise `Unavailable`. Its inner exception is an `AggregateException` of each relay's failure, in order.
- **The latest round** is the first that verifies. How old it may be stays the core's judgment
  ([ADR-1008](1008-pulse-staleness-is-judged-per-beacon.md)).
- **Resilience.** The named client keeps the standard resilience handler, with its pipeline selected per relay by
  `SelectPipelineByAuthority()`, so each relay has a circuit breaker of its own. A relay gets one attempt per fetch:
  the retry strategy handles no outcome, since its attempts can't be set to 0, and the attempt and total timeouts are
  both 5 seconds. The next relay is the retry, and four relays that hang take 20 seconds, within the collector's
  30-second fetch timeout.

## Options considered

- **A list of base addresses that `BaseAddress` defaults into.** Two settings would name the first relay, and a list
  filled by its initializer can't be replaced from `appsettings.json`, which appends to it.
- **A `Mirrors` list filled with the defaults by its initializer.** `appsettings.json` would append to the defaults
  instead of replacing them.
- **`IList<Uri>?` instead of an array.** JSON `[]` leaves it `null`, so `appsettings.json` couldn't turn the mirrors
  off.
- **The default mirrors only while `BaseAddress` is the default.** One setting would change what another means; a host
  with a relay of its own that wants no other sets `Mirrors` to `[]`.
- **Race the relays, as the Go client races the two fastest.** Every relay would serve twice the requests, for a
  beacon the collector reads in the background, where a second's latency doesn't matter (ADR-1002).
- **Send each request to the fastest relay, as the JavaScript client does.** Background requests and state, and a
  relay that fails is left only at the next timing.
- **The standard hedging handler with routing groups.** Hedging ends at the first HTTP success, before the beacon
  verifies the round, so a relay that answers 200 with a round that fails verification ends it; and it takes the
  standard resilience handler's place on the client.
- **Retries within a relay.** Three attempts within 25 seconds spend the collector's 30 on one relay that hangs.
- **404 and 425 as final answers.** A relay that lags, or a cache's 404 for a round just published, would hide a round
  the other relays serve.

## Consequences

- A relay that is down, slow, lagging or serving bad data costs one attempt, and the beacon returns verified rounds
  while any relay serves them.
- A host with one relay, `Mirrors` set to `[]`, gets one attempt per fetch instead of three; a failed fetch waits for
  the collector's back-off, as every outage does (ADR-1002).
- A fetch of a round not yet published asks every relay before it answers `PulseNotFound`.
- A host that lets only some hosts out names its relays in `BaseAddress` and `Mirrors`.
- `DrandRoundVerifier` and the checks of a round stay as they are.

## References

- ADR-1002; ADR-1008; ADR-1010; ADR-1020; [#39](https://github.com/NCodeGroup/Randomness/issues/39) and
  [#40](https://github.com/NCodeGroup/Randomness/issues/40).
- `src/NCode.Randomness.Drand/DrandBeaconOptions.cs`, `src/NCode.Randomness.Drand/DrandRandomnessBuilderExtensions.cs`
  and `src/NCode.Randomness.Drand/Http/DrandApi.cs`.
- drand-client's `lib/fastest-node-client.ts` (https://github.com/drand/drand-client); go-clients'
  `client/optimizing.go` (https://github.com/drand/go-clients).
