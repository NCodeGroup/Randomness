### Added

- `NCode.Randomness`, `NCode.Randomness.Curby`, `NCode.Randomness.Nist` and `NCode.Randomness.Drand` are trimmable and
  native AOT compatible: each sets `IsTrimmable` and `IsAotCompatible`, builds with no trim or AOT warning and binds its
  configuration section with the configuration binding source generator, so an application that publishes with trimming
  or `PublishAot` can use them. A smoke application, `tests/NCode.Randomness.AotSmoke`, runs every package under
  `PublishAot`, and `./build/Test-Aot.ps1`, which CI runs, publishes and runs it
  ([ADR-1023](docs/decisions/1023-the-four-packages-are-trim-and-native-aot-compatible-and-a-published-smoke-application-proves-it.md)).
- A guide, [Publish with trimming or native AOT](https://randomness.ncode.io/guides/publish-with-native-aot/), shows
  what to set in an application and what to watch for.

### Changed

- `AddBeacon<TBeacon>()` declares that the public constructors of `TBeacon` are kept when an application trims or
  compiles ahead of time. A call with a concrete beacon type needs no change, and one from a generic method whose type
  argument has no annotation gets the trim warning IL2091
  ([ADR-1023](docs/decisions/1023-the-four-packages-are-trim-and-native-aot-compatible-and-a-published-smoke-application-proves-it.md)).
