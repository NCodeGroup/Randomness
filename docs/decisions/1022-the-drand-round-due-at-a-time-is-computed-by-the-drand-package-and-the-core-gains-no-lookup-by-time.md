# 1022. The drand round due at a time is computed by the drand package, and the core gains no lookup by time

- **Status:** Accepted
- **Date:** 2026-12-13
- **Deciders:** NCode Group maintainers

## Context

drand's Go and JavaScript clients fetch the round due at a given time. The JavaScript client's `fetchBeaconByTime`
fetches the round its `roundAt` computes, `⌊(time − genesis) / period⌋ + 1`, and `roundAt` throws for a time before
genesis (drand-client's `lib/index.ts` and `lib/util.ts`, read 2026-12-13). The Go client's `RoundAt` answers drand's
`CurrentRound`, the same formula in whole seconds, which answers round 1 for a time before genesis (drand's
`common/time.go`, read 2026-12-13).

A drand chain's rounds are due on a fixed schedule: round 1 at the genesis time, and each later round a period after
the one before
([ADR-1010](1010-drand-rounds-are-verified-against-the-pinned-quicknet-key-with-a-managed-bls12-381-library.md),
[ADR-1020](1020-drands-default-chain-is-a-beacon-of-its-own-beside-quicknet-and-evmnet-is-left-out.md)). Neither
CURBy's rounds nor NIST's pulse indexes follow a schedule that maps a time to a round. The drand beacon fetches a round
by number, and a caller reaches it through `IRandomnessBeacon.GetPulseAsync` or
`IVerifiableRandomFactory.CreateAsync(beacon, round, context, cancellationToken)`; the beacon's type is internal. The
core never changes for a vendor ([beacon-adapters.md](../beacon-adapters.md)).

## Decision

The drand package computes the round due at a time, and the calls that fetch a round by number fetch it.

- **`DrandRounds`**, a public static class of `NCode.Randomness.Drand`, has `RoundAt(DateTimeOffset time)`, the
  quicknet round due at `time`, and `TimeOf(long round)`, the time a quicknet round is due, which is its pulse's
  `Timestamp`. With the default chain (ADR-1020), `RoundAt(string chainHash, DateTimeOffset time)` and
  `TimeOf(string chainHash, long round)` take a chain by its hash, and throw `ArgumentException` for a chain the
  package doesn't pin.
- **The round due at a time** is the last round whose time is at or before it, `⌊(time − genesis) / period⌋ + 1`,
  computed from the instant's ticks, whatever the time's offset. A time on a round's time is that round, and a time
  between two rounds is the earlier, as both drand clients answer.
- **A time before genesis** throws `ArgumentOutOfRangeException`: no round was due then, and round 1, which the Go
  client answers, was published after it.
- **A time in the future** is the round that will be due then, so a draw can commit to a round by its time
  ([ADR-1004](1004-reproducible-draws-are-a-versioned-specified-algorithm-and-never-a-secure-random.md)). A fetch of
  it answers `PulseNotFound` until the relays publish it.
- **`TimeOf`** throws `ArgumentOutOfRangeException` for a round below 1, or past the last round whose time
  `DateTimeOffset` can hold.
- **A round is fetched as it is fetched by number**, such as with
  `IVerifiableRandomFactory.CreateAsync("drand", DrandRounds.RoundAt(time), context, cancellationToken)`.
  `IRandomnessBeacon`, the factory and the CURBy and NIST adapters stay as they are.

## Options considered

- **A member of `IRandomnessBeacon`, with a default implementation.** The core's port would change for one vendor, and
  a default that throws turns a beacon without a schedule into a failure at run time.
- **An interface in the core that a beacon opts into.** Still a change to the core for one adapter, and a caller would
  have to find the beacon behind the port and cast it.
- **A method of the drand package that fetches by time.** It would need a public drand client beside the registered
  beacon, a second way to fetch, for what `RoundAt` and a fetch by number do together.
- **Round 1 for a time before genesis, as the Go client answers.** A caller asking for the round due at a time would
  get a round published after it.

## Consequences

- The lookup is arithmetic, offline and deterministic, so a caller can compute a round to commit to before it exists.
- A round is due a moment before every relay serves it: a fetch of `RoundAt(DateTimeOffset.UtcNow)` can answer
  `PulseNotFound`, and the caller fetches the round before it or tries again.
- The core and the other adapters stay as they are.

## References

- ADR-1010; ADR-1020;
  [ADR-1004](1004-reproducible-draws-are-a-versioned-specified-algorithm-and-never-a-secure-random.md);
  [beacon-adapters.md](../beacon-adapters.md); [#39](https://github.com/NCodeGroup/Randomness/issues/39) and
  [#41](https://github.com/NCodeGroup/Randomness/issues/41).
- drand-client's `lib/index.ts` and `lib/util.ts` (https://github.com/drand/drand-client); drand's `common/time.go`
  (https://github.com/drand/drand).
