# Changelog

All notable changes to this project are documented in this file. The format follows
[Keep a Changelog 1.1.0](https://keepachangelog.com/en/1.1.0/), and the project adheres to
[Semantic Versioning](https://semver.org/).

## [Unreleased]

### Changed

- Package validation compares each package with the published 1.1.0 package.
- The comments in `.github/workflows/codeql.yml` and `.devcontainer/Dockerfile` wrap at 120 columns
  ([NCodeGroup/project-template#678](https://github.com/NCodeGroup/project-template/issues/678)).
- `.github/workflows/code-review.yml` no longer carries ADR-0009's cooldown exception comment for NCode Review
  v1.7.0, which stays pinned ([#37](https://github.com/NCodeGroup/Randomness/issues/37),
  [ADR-0009](docs/decisions/project-template/0009-new-dependency-versions-wait-a-cooldown.md)).
- CodeQL's language detection in `.github/workflows/codeql.yml` counts a JavaScript or TypeScript file only outside
  folders whose names start with a dot, which CodeQL's JavaScript extractor skips
  ([NCodeGroup/project-template#671](https://github.com/NCodeGroup/project-template/issues/671)).
- `.github/workflows/publish.yml` publishes packages from a release tag whose commit the default branch or a
  protected release line holds, a branch such as `release/v1.2` whose rulesets require a pull request and refuse
  force pushes and deletion; `GOVERNANCE.md` and `docs/assurance-case.md` say so
  ([ADR-0074](docs/decisions/project-template/0074-images-publish-from-protected-release-lines-and-only-where-releases-publish-and-their-check-caches-layers.md)).
- `AGENTS.md`'s Landing section says that a push workflow with no run on a merge commit two hours after it landed
  stops the line, as a failed run does
  ([ADR-0080](docs/decisions/project-template/0080-a-push-workflow-that-doesnt-run-on-a-merge-commit-stops-the-line.md)).
- `CONTRIBUTING.md` says a change writes its changelog entries to a file of its own in `changelog.d/`, which
  `.template/Publish-Release.ps1` publishes as the notes of the release its merge makes
  ([ADR-0081](docs/decisions/project-template/0081-changelog-entries-are-a-file-per-plan-and-the-merge-settles-the-version.md)).
- The repository follows project-template v0.165.0.

### Fixed

- The publish workflow names the default branch when it refuses a release tag whose commit isn't on it
  ([NCodeGroup/project-template#707](https://github.com/NCodeGroup/project-template/pull/707)).
- A release whose push event GitHub drops is still tagged and published: `.github/workflows/tag-release.yml` also
  runs every hour and finishes the newest release when its tag or GitHub release is missing
  ([NCodeGroup/project-template#731](https://github.com/NCodeGroup/project-template/issues/731)).
- `.github/workflows/codeql.yml` skips its jobs in a merge queue, where GitHub's code-scanning rule doesn't apply
  and the push run analyzes the same merge commit, so an upload after the queue merged no longer fails on the merge
  commit ([ADR-0084](docs/decisions/project-template/0084-a-merge-queues-codeql-run-analyzes-nothing.md)).

## [1.1.0] - 2026-11-30

### Added

- A dev container, `.devcontainer/`, opens the repository in a GitHub Codespace or in VS Code with Dev Containers,
  with PowerShell 7 and the .NET SDK installed.
- CI checks that every relative link in the repository's Markdown files resolves, and a dependency review fails a
  pull request that adds a dependency with a known vulnerability.

### Changed

- Package validation compares each package with the published 1.0.0 package.
- `README.md` and `CONTRIBUTING.md` state the contribution policy, `curated`: issues and discussion are welcome, and
  code is by invitation while the design settles; `docs/replies.md` holds the replies the maintainers post
  ([#35](https://github.com/NCodeGroup/Randomness/issues/35)).
- Each package's readme, which nuget.org shows, opens with the package's name and its CI, target framework,
  documentation and license badges, in a block that project-template updates render.
- The repository follows project-template v0.153.0.

## [1.0.0] - 2026-11-25

### Added

- `ISecureRandom`, registered by `AddRandomness()`: an NIST SP 800-90A HMAC_DRBG with HMAC-SHA-512 per processor,
  buffered, seeded and reseeded from the operating system's CSPRNG, and reseeded with every beacon pulse mixed in, after
  `ReseedInterval` and after `ReseedAfterBytes`.
- `SystemRandomSource.Instance`: the operating system's CSPRNG as an `ISecureRandom`.
- `RandomnessHost`, for console tools and libraries without dependency injection: `RandomnessHost.CreateBuilder()`
  takes the options, configuration section and beacons `AddRandomness()` takes, `BuildAsync()` validates the options
  and starts the background beacon collection, and `DisposeAsync()` stops it and zeroes the generator's state
  ([#4](https://github.com/NCodeGroup/Randomness/issues/4),
  [ADR-1011](docs/decisions/1011-the-generator-is-composed-without-a-host-by-a-builder-over-a-private-service-container.md)).
- `IRandomSource` extension members: unbiased `NextInteger<T>` for every integer type from `byte` to `UInt128`, with
  or without bounds, `NextDouble`, `NextSingle`, `NextBoolean`, `NextGuid` (version 4), `GetBytes`, `Shuffle`,
  `GetItem`, `GetItems`, `GetString` and `AsRandom`.
- `IRandomnessBeacon` and `BeaconPulse`, the port a beacon adapter implements, registered with `AddBeacon<TBeacon>()`.
- A background beacon collector with `Continuous`, `InitializeOnly` and `Offline` modes, per-fetch timeouts,
  exponential back-off with jitter, an optional `RequireInitialPulse` start check, and a pulse age limit per beacon,
  `MaxPulseAgeByBeacon` ([ADR-1008](docs/decisions/1008-pulse-staleness-is-judged-per-beacon.md)).
- `IBeaconStatus`, the health check `AddRandomnessBeacons()`, and the metrics `ncode.randomness.beacon.pulses` and
  `ncode.randomness.generator.reseeds`.
- Reproducible draws: `IVerifiableRandomFactory` and `VerifiableRandom`, algorithm `ncode-randomness-draw/1`, specified
  in `docs/draws.md` with a reference implementation.
- `NCode.Randomness.Curby`: the CURBy beacon, `AddCurbyBeacon()`, over the CURBy-RNG Twine chain, and the CURBy-Q
  beacon, `AddCurbyQuantumBeacon()`, named `curby-q`, over the rounds of the CURBy-Q (DIRNG) chain, with settings in
  `RandomnessBeacons:Curby`
  ([#1](https://github.com/NCodeGroup/Randomness/issues/1),
  [ADR-1007](docs/decisions/1007-curby-q-rounds-are-verified-as-curbys-client-verifies-them-and-their-extraction-is-left-to-curby-verify.md)).
- Offline verifiers that check a published draw without the network: `CurbyPulseVerifier` and
  `CurbyQuantumRoundVerifier` in `NCode.Randomness.Curby`, `NistPulseVerifier` in `NCode.Randomness.Nist` and
  `DrandRoundVerifier` in `NCode.Randomness.Drand` verify the documents a caller supplies, as the vendor serves
  them, by the beacon's own checks against its pinned anchor, and return the pulse `VerifiableRandom.Create`
  derives the draw from
  ([#3](https://github.com/NCodeGroup/Randomness/issues/3),
  [ADR-1013](docs/decisions/1013-supplied-beacon-documents-are-verified-offline-by-each-beacons-own-checks.md)).
- `NCode.Randomness.Nist`: the NIST Randomness Beacon 2.0 beacon, `AddNistBeacon()`, named `nist`, over chain 2 of
  `https://beacon.nist.gov/beacon/2.0/`, with settings in `RandomnessBeacons:Nist`
  ([#2](https://github.com/NCodeGroup/Randomness/issues/2),
  [ADR-1009](docs/decisions/1009-nist-pulses-are-verified-against-pinned-certificates-and-their-hash-chain-before-any-byte-is-used.md)).
- `NCode.Randomness.Drand`: the drand beacon, `AddDrandBeacon()`, named `drand`, over the League of Entropy's quicknet
  chain, with settings in `RandomnessBeacons:Drand`
  ([#2](https://github.com/NCodeGroup/Randomness/issues/2),
  [ADR-1010](docs/decisions/1010-drand-rounds-are-verified-against-the-pinned-quicknet-key-with-a-managed-bls12-381-library.md)).
- The CURBy and NIST adapters fetch each chain or certificate once for every caller, under its own 30-second timeout,
  and remember a failed fetch for `RandomnessBeacons:Curby:ChainRetryDelay` or
  `RandomnessBeacons:Nist:CertificateRetryDelay` (default 1 minute) before they try it again.
- Each package's readme shows samples that are compiled, passing tests copied in by MarkdownSnippets, links the
  documentation site, and, for `NCode.Randomness`, links each beacon adapter package on nuget.org
  ([ADR-1014](docs/decisions/1014-readme-samples-are-compiled-tests-that-markdownsnippets-copies-into-the-readmes.md)).
- A documentation site, https://randomness.ncode.io/, which is each package's project page on nuget.org, built from
  `docs/site/` by the shared NCodeGroup/docs toolchain and published from the default branch: a quick start, a guide
  to choosing an API, guides to making secrets, drawing values, adding beacons, choosing a mode, running without a
  host, running and checking public draws and monitoring the beacons, the concepts behind them, a reference of every
  beacon and setting, the draw algorithm, and an API map of every public member that the gate checks against the
  packages' public API; every C# sample on it is a compiled, passing test
  ([ADR-1015](docs/decisions/1015-the-documentation-site-is-narrative-guides-built-by-a-shared-toolchain-outside-this-repository.md),
  [ADR-1016](docs/decisions/1016-site-samples-are-compiled-tests-in-a-project-of-their-own-included-by-key-when-the-site-is-built.md),
  [ADR-1018](docs/decisions/1018-the-documentation-site-is-published-to-github-pages-from-the-default-branch.md),
  [ADR-1019](docs/decisions/1019-the-documentation-site-is-served-at-randomness-ncode-io.md)).

### Security

- Beacon pulses are only additional input to the secure generator, so its output is at least as unpredictable as the
  operating system's generator, whatever a beacon publishes.
- CURBy pulses, fetched or supplied to `CurbyPulseVerifier`, are verified before use: the chain hashes to a pinned
  content identifier, every document hashes to its content identifier and has only the members Twine defines, every
  signature is canonical RS256 by the chain's key, and every salt matches its precommitment, so no server can change
  a pulse's randomness without breaking a check
  ([#3](https://github.com/NCodeGroup/Randomness/issues/3),
  [ADR-1013](docs/decisions/1013-supplied-beacon-documents-are-verified-offline-by-each-beacons-own-checks.md)).
- CURBy-Q rounds, fetched or supplied to `CurbyQuantumRoundVerifier`, are verified before use: the chain hashes to a
  pinned content identifier, every pulse of the round is signed by its key and follows the one before, a pulse of the
  pinned Bell chain answers the request with the precommitted data hash before the precommit, and the seed expands by
  SHAKE256 from the seed-chain pulse after the precommit to the parameters the round commits to. The Bell-test
  certificate and the Trevisan extraction are verified only out of process, by CURBy's `curby_verify`
  ([#1](https://github.com/NCodeGroup/Randomness/issues/1),
  [#3](https://github.com/NCodeGroup/Randomness/issues/3),
  [ADR-1007](docs/decisions/1007-curby-q-rounds-are-verified-as-curbys-client-verifies-them-and-their-extraction-is-left-to-curby-verify.md),
  [ADR-1013](docs/decisions/1013-supplied-beacon-documents-are-verified-offline-by-each-beacons-own-checks.md)).
- NIST pulses, fetched or supplied to `NistPulseVerifier`, are verified before use: the certificate hashes to a pinned
  identifier and covers the pulse's timestamp, the RSA signature verifies over the pulse's signed fields, the output
  value is the hash of those fields and the signature, and the pulse chains to its predecessor's output and matches its
  precommitment
  ([#2](https://github.com/NCodeGroup/Randomness/issues/2),
  [#3](https://github.com/NCodeGroup/Randomness/issues/3),
  [ADR-1009](docs/decisions/1009-nist-pulses-are-verified-against-pinned-certificates-and-their-hash-chain-before-any-byte-is-used.md),
  [ADR-1013](docs/decisions/1013-supplied-beacon-documents-are-verified-offline-by-each-beacons-own-checks.md)).
- drand rounds, fetched or supplied to `DrandRoundVerifier`, are verified before use: the BLS signature of the round
  number, hashed to the curve as RFC 9380 specifies, verifies against the pinned quicknet group key, and the randomness
  is the SHA-256 of that signature
  ([#2](https://github.com/NCodeGroup/Randomness/issues/2),
  [#3](https://github.com/NCodeGroup/Randomness/issues/3),
  [ADR-1010](docs/decisions/1010-drand-rounds-are-verified-against-the-pinned-quicknet-key-with-a-managed-bls12-381-library.md),
  [ADR-1013](docs/decisions/1013-supplied-beacon-documents-are-verified-offline-by-each-beacons-own-checks.md)).
- Each beacon adapter's `BaseAddress` must be an absolute `https` URL ending in `/`, with no user info, query or
  fragment, so no credential written into a configured address reaches a logged request.
- Pulses that roll back, switch chains, reuse an accepted round with other content, or are out of date by their
  timestamp are refused.
- Dependency injection registers the secure generator, and `RandomnessHost` exposes it, only as `ISecureRandom`,
  never as the plain `IRandomSource`, and a disposed generator or draw throws instead of returning bytes
  ([#4](https://github.com/NCodeGroup/Randomness/issues/4)).
- Generator state, seeds and every buffer that holds them live on the stack or in pinned memory, never in a shared
  array pool, and are zeroed after use; served bytes are erased from the buffers, and state is zeroed on disposal
  ([ADR-1012](docs/decisions/1012-secrets-live-only-in-stack-or-pinned-memory-and-the-packages-take-no-buffer-library-dependency.md)).

## [0.5.3] - 2026-11-25

### Added

- Each package's readme shows samples that are compiled, passing tests copied in by MarkdownSnippets, links the
  documentation site, and, for `NCode.Randomness`, links each beacon adapter package on nuget.org
  ([ADR-1014](docs/decisions/1014-readme-samples-are-compiled-tests-that-markdownsnippets-copies-into-the-readmes.md)).
- A documentation site, https://randomness.ncode.io/, which is each package's project page on nuget.org, built from
  `docs/site/` by the shared NCodeGroup/docs toolchain and published from the default branch: a quick start, a guide
  to choosing an API, guides to making secrets, drawing values, adding beacons, choosing a mode, running without a
  host, running and checking public draws and monitoring the beacons, the concepts behind them, a reference of every
  beacon and setting, the draw algorithm, and an API map of every public member that the gate checks against the
  packages' public API; every C# sample on it is a compiled, passing test
  ([ADR-1015](docs/decisions/1015-the-documentation-site-is-narrative-guides-built-by-a-shared-toolchain-outside-this-repository.md),
  [ADR-1016](docs/decisions/1016-site-samples-are-compiled-tests-in-a-project-of-their-own-included-by-key-when-the-site-is-built.md),
  [ADR-1018](docs/decisions/1018-the-documentation-site-is-published-to-github-pages-from-the-default-branch.md),
  [ADR-1019](docs/decisions/1019-the-documentation-site-is-served-at-randomness-ncode-io.md)).

## [0.5.2] - 2026-11-25

### Fixed

- The CURBy, NIST and drand parsers refuse a document whose text is not well-formed Unicode, invalid UTF-8 or an
  unpaired surrogate escape, with their own format exception, `TwineFormatException`, `NistFormatException` or
  `DrandFormatException`, instead of letting an `InvalidOperationException` escape
  ([#24](https://github.com/NCodeGroup/Randomness/issues/24)).

## [0.5.1] - 2026-11-25

### Added

- The `NCode.Randomness` package's readme links each beacon adapter package on nuget.org.

## [0.5.0] - 2026-11-25

### Added

- Offline verifiers that check a published draw without the network: `CurbyPulseVerifier` and
  `CurbyQuantumRoundVerifier` in `NCode.Randomness.Curby`, `NistPulseVerifier` in `NCode.Randomness.Nist` and
  `DrandRoundVerifier` in `NCode.Randomness.Drand` verify the documents a caller supplies, as the vendor serves
  them, by the beacon's own checks against its pinned anchor, and return the pulse `VerifiableRandom.Create`
  derives the draw from
  ([#3](https://github.com/NCodeGroup/Randomness/issues/3),
  [ADR-1013](docs/decisions/1013-supplied-beacon-documents-are-verified-offline-by-each-beacons-own-checks.md)).

### Security

- CURBy pulses, fetched or supplied to `CurbyPulseVerifier`, are verified before use: the chain hashes to a pinned
  content identifier, every document hashes to its content identifier and has only the members Twine defines, every
  signature is canonical RS256 by the chain's key, and every salt matches its precommitment, so no server can change
  a pulse's randomness without breaking a check
  ([#3](https://github.com/NCodeGroup/Randomness/issues/3),
  [ADR-1013](docs/decisions/1013-supplied-beacon-documents-are-verified-offline-by-each-beacons-own-checks.md)).
- CURBy-Q rounds, fetched or supplied to `CurbyQuantumRoundVerifier`, are verified before use: the chain hashes to a
  pinned content identifier, every pulse of the round is signed by its key and follows the one before, a pulse of the
  pinned Bell chain answers the request with the precommitted data hash before the precommit, and the seed expands by
  SHAKE256 from the seed-chain pulse after the precommit to the parameters the round commits to. The Bell-test
  certificate and the Trevisan extraction are verified only out of process, by CURBy's `curby_verify`
  ([#1](https://github.com/NCodeGroup/Randomness/issues/1),
  [#3](https://github.com/NCodeGroup/Randomness/issues/3),
  [ADR-1007](docs/decisions/1007-curby-q-rounds-are-verified-as-curbys-client-verifies-them-and-their-extraction-is-left-to-curby-verify.md),
  [ADR-1013](docs/decisions/1013-supplied-beacon-documents-are-verified-offline-by-each-beacons-own-checks.md)).
- NIST pulses, fetched or supplied to `NistPulseVerifier`, are verified before use: the certificate hashes to a pinned
  identifier and covers the pulse's timestamp, the RSA signature verifies over the pulse's signed fields, the output
  value is the hash of those fields and the signature, and the pulse chains to its predecessor's output and matches its
  precommitment
  ([#2](https://github.com/NCodeGroup/Randomness/issues/2),
  [#3](https://github.com/NCodeGroup/Randomness/issues/3),
  [ADR-1009](docs/decisions/1009-nist-pulses-are-verified-against-pinned-certificates-and-their-hash-chain-before-any-byte-is-used.md),
  [ADR-1013](docs/decisions/1013-supplied-beacon-documents-are-verified-offline-by-each-beacons-own-checks.md)).
- drand rounds, fetched or supplied to `DrandRoundVerifier`, are verified before use: the BLS signature of the round
  number, hashed to the curve as RFC 9380 specifies, verifies against the pinned quicknet group key, and the randomness
  is the SHA-256 of that signature
  ([#2](https://github.com/NCodeGroup/Randomness/issues/2),
  [#3](https://github.com/NCodeGroup/Randomness/issues/3),
  [ADR-1010](docs/decisions/1010-drand-rounds-are-verified-against-the-pinned-quicknet-key-with-a-managed-bls12-381-library.md),
  [ADR-1013](docs/decisions/1013-supplied-beacon-documents-are-verified-offline-by-each-beacons-own-checks.md)).

## [0.4.1] - 2026-11-25

### Security

- Generator state, seeds and every buffer that holds them live on the stack or in pinned memory, never in a shared
  array pool, and are zeroed after use; served bytes are erased from the buffers, and state is zeroed on disposal
  ([ADR-1012](docs/decisions/1012-secrets-live-only-in-stack-or-pinned-memory-and-the-packages-take-no-buffer-library-dependency.md)).

## [0.4.0] - 2026-11-25

### Added

- `RandomnessHost`, for console tools and libraries without dependency injection: `RandomnessHost.CreateBuilder()`
  takes the options, configuration section and beacons `AddRandomness()` takes, `BuildAsync()` validates the options
  and starts the background beacon collection, and `DisposeAsync()` stops it and zeroes the generator's state
  ([#4](https://github.com/NCodeGroup/Randomness/issues/4),
  [ADR-1011](docs/decisions/1011-the-generator-is-composed-without-a-host-by-a-builder-over-a-private-service-container.md)).

### Security

- Dependency injection registers the secure generator, and `RandomnessHost` exposes it, only as `ISecureRandom`,
  never as the plain `IRandomSource`, and a disposed generator or draw throws instead of returning bytes
  ([#4](https://github.com/NCodeGroup/Randomness/issues/4)).

## [0.3.0] - 2026-11-25

### Added

- `NCode.Randomness.Nist`: the NIST Randomness Beacon 2.0 beacon, `AddNistBeacon()`, named `nist`, over chain 2 of
  `https://beacon.nist.gov/beacon/2.0/`, with settings in `RandomnessBeacons:Nist`
  ([#2](https://github.com/NCodeGroup/Randomness/issues/2),
  [ADR-1009](docs/decisions/1009-nist-pulses-are-verified-against-pinned-certificates-and-their-hash-chain-before-any-byte-is-used.md)).
- `NCode.Randomness.Drand`: the drand beacon, `AddDrandBeacon()`, named `drand`, over the League of Entropy's quicknet
  chain, with settings in `RandomnessBeacons:Drand`
  ([#2](https://github.com/NCodeGroup/Randomness/issues/2),
  [ADR-1010](docs/decisions/1010-drand-rounds-are-verified-against-the-pinned-quicknet-key-with-a-managed-bls12-381-library.md)).
- The CURBy and NIST adapters fetch each chain or certificate once for every caller, under its own 30-second timeout,
  and remember a failed fetch for `RandomnessBeacons:Curby:ChainRetryDelay` or
  `RandomnessBeacons:Nist:CertificateRetryDelay` (default 1 minute) before they try it again.

### Security

- NIST pulses are verified before use: the certificate hashes to a pinned identifier and covers the pulse's timestamp,
  the RSA signature verifies over the pulse's signed fields, the output value is the hash of those fields and the
  signature, and the pulse chains to its predecessor's output and matches its precommitment
  ([#2](https://github.com/NCodeGroup/Randomness/issues/2),
  [ADR-1009](docs/decisions/1009-nist-pulses-are-verified-against-pinned-certificates-and-their-hash-chain-before-any-byte-is-used.md)).
- drand rounds are verified before use: the BLS signature of the round number, hashed to the curve as RFC 9380
  specifies, verifies against the pinned quicknet group key, and the randomness is the SHA-256 of that signature
  ([#2](https://github.com/NCodeGroup/Randomness/issues/2),
  [ADR-1010](docs/decisions/1010-drand-rounds-are-verified-against-the-pinned-quicknet-key-with-a-managed-bls12-381-library.md)).
- Each beacon adapter's `BaseAddress` must be an absolute `https` URL ending in `/`, with no user info, query or
  fragment, so no credential written into a configured address reaches a logged request.

## [0.2.0] - 2026-11-25

### Added

- `ISecureRandom`, registered by `AddRandomness()`: an NIST SP 800-90A HMAC_DRBG with HMAC-SHA-512 per processor,
  buffered, seeded and reseeded from the operating system's CSPRNG, and reseeded with every beacon pulse mixed in, after
  `ReseedInterval` and after `ReseedAfterBytes`.
- `SystemRandomSource.Instance`: the operating system's CSPRNG as an `ISecureRandom`.
- `IRandomSource` extension members: unbiased `NextInteger<T>` for every integer type from `byte` to `UInt128`, with
  or without bounds, `NextDouble`, `NextSingle`, `NextBoolean`, `NextGuid` (version 4), `GetBytes`, `Shuffle`,
  `GetItem`, `GetItems`, `GetString` and `AsRandom`.
- `IRandomnessBeacon` and `BeaconPulse`, the port a beacon adapter implements, registered with `AddBeacon<TBeacon>()`.
- A background beacon collector with `Continuous`, `InitializeOnly` and `Offline` modes, per-fetch timeouts,
  exponential back-off with jitter, an optional `RequireInitialPulse` start check, and a pulse age limit per beacon,
  `MaxPulseAgeByBeacon` ([ADR-1008](docs/decisions/1008-pulse-staleness-is-judged-per-beacon.md)).
- `IBeaconStatus`, the health check `AddRandomnessBeacons()`, and the metrics `ncode.randomness.beacon.pulses` and
  `ncode.randomness.generator.reseeds`.
- Reproducible draws: `IVerifiableRandomFactory` and `VerifiableRandom`, algorithm `ncode-randomness-draw/1`, specified
  in `docs/draws.md` with a reference implementation.
- `NCode.Randomness.Curby`: the CURBy beacon, `AddCurbyBeacon()`, over the CURBy-RNG Twine chain, and the CURBy-Q
  beacon, `AddCurbyQuantumBeacon()`, named `curby-q`, over the rounds of the CURBy-Q (DIRNG) chain, with settings in
  `RandomnessBeacons:Curby`
  ([#1](https://github.com/NCodeGroup/Randomness/issues/1),
  [ADR-1007](docs/decisions/1007-curby-q-rounds-are-verified-as-curbys-client-verifies-them-and-their-extraction-is-left-to-curby-verify.md)).

### Security

- Beacon pulses are only additional input to the secure generator, so its output is at least as unpredictable as the
  operating system's generator, whatever a beacon publishes.
- CURBy pulses are verified before use: the chain hashes to a pinned content identifier, every document hashes to its
  content identifier and has only the members Twine defines, every signature is canonical RS256 by the chain's key,
  and every salt matches its precommitment, so no server can change a pulse's randomness without breaking a check.
- CURBy-Q rounds are verified before use: the chain hashes to a pinned content identifier, every pulse of the round is
  signed by its key and follows the one before, a pulse of the pinned Bell chain answers the request with the
  precommitted data hash before the precommit, and the seed expands by SHAKE256 from the seed-chain pulse after the
  precommit to the parameters the round commits to. The Bell-test certificate and the Trevisan extraction are verified
  only out of process, by CURBy's `curby_verify`
  ([#1](https://github.com/NCodeGroup/Randomness/issues/1),
  [ADR-1007](docs/decisions/1007-curby-q-rounds-are-verified-as-curbys-client-verifies-them-and-their-extraction-is-left-to-curby-verify.md)).
- Pulses that roll back, switch chains, reuse an accepted round with other content, or are out of date by their
  timestamp are refused.
- Dependency injection registers the secure generator only as `ISecureRandom`, never as the plain `IRandomSource`, and
  a disposed generator or draw throws instead of returning bytes.
- Generator state lives in pinned memory, served bytes are erased from the buffers, and state is zeroed on disposal.

[unreleased]: https://github.com/NCodeGroup/Randomness/compare/v1.1.0...HEAD
[1.1.0]: https://github.com/NCodeGroup/Randomness/compare/v1.0.0...v1.1.0
[1.0.0]: https://github.com/NCodeGroup/Randomness/compare/v0.5.3...v1.0.0
[0.5.3]: https://github.com/NCodeGroup/Randomness/compare/v0.5.2...v0.5.3
[0.5.2]: https://github.com/NCodeGroup/Randomness/compare/v0.5.1...v0.5.2
[0.5.1]: https://github.com/NCodeGroup/Randomness/compare/v0.5.0...v0.5.1
[0.5.0]: https://github.com/NCodeGroup/Randomness/compare/v0.4.1...v0.5.0
[0.4.1]: https://github.com/NCodeGroup/Randomness/compare/v0.4.0...v0.4.1
[0.4.0]: https://github.com/NCodeGroup/Randomness/compare/v0.3.0...v0.4.0
[0.3.0]: https://github.com/NCodeGroup/Randomness/compare/v0.2.0...v0.3.0
[0.2.0]: https://github.com/NCodeGroup/Randomness/releases/tag/v0.2.0
