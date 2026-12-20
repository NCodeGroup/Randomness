# Changelog

All notable changes to this project are documented in this file. The format follows
[Keep a Changelog 1.1.0](https://keepachangelog.com/en/1.1.0/), and the project adheres to
[Semantic Versioning](https://semver.org/).

## [Unreleased]

## [1.6.0] - 2026-12-18

### Added

- `./build/gate.ps1` fails an argument that nests a call inside another call's arguments in any C# file, with
  `build/Assert-NestedCalls.ps1`, which reads each file's syntax tree
  ([#95](https://github.com/NCodeGroup/Randomness/issues/95)).

### Changed

- Package validation compares each package with the published 1.5.0 package.
- `AGENTS.md` asks for a test that gives each member a verifier requires to be a string a value that is not one, and
  NIST's pulse parser has that test for a `version` that is a number
  ([#97](https://github.com/NCodeGroup/Randomness/issues/97)).
- `AGENTS.md` and ADR-1023 say which new public members get a line in the native AOT smoke application: each one
  with a body of its own, and none that only holds a value
  ([#96](https://github.com/NCodeGroup/Randomness/issues/96),
  [ADR-1023](docs/decisions/1023-the-four-packages-are-trim-and-native-aot-compatible-and-a-published-smoke-application-proves-it.md)).
- The documentation site is built with NCodeGroup/docs v0.29.0: the beacon matrix links each beacon's decision record
  by its number alone, and the site's build shows the record's title and fails a link to a record this repository
  does not have ([#93](https://github.com/NCodeGroup/Randomness/issues/93)).
- The site's navigation labels the concept pages "Secret and public randomness" and "Verification and trust anchors"
  as "Secret and public" and "Trust anchors", so each label keeps to one line
  ([#87](https://github.com/NCodeGroup/Randomness/issues/87)).
- The repository follows project-template v0.212.0, whose `.template/Test-NestedCalls.ps1` names each call nested in
  another call's arguments, whose `build/dod.ps1` takes `-SkipCoverage` and checks a library's README layout, whose
  `Get-PlanState.ps1 -ProtectedPathsList` prints the protected paths a branch changes, and whose plan format and
  planning, review and landing commands take many fixes
  ([ADR-0909](docs/decisions/project-template/0909-a-session-on-any-model-starts-plan-fable-which-hands-the-planning-to-a-subagent-on-fable.md),
  [ADR-0910](docs/decisions/project-template/0910-the-templates-javascript-modules-carry-the-templates-copyright-and-license.md),
  [ADR-0911](docs/decisions/project-template/0911-property-tests-use-the-fscheck-package-for-the-projects-xunit-version.md),
  [ADR-0912](docs/decisions/project-template/0912-a-pull-request-whose-plan-fixes-the-failed-runs-lands-while-the-line-is-stopped.md)).
- `AGENTS.md` says a pull request whose plan names each failed run it fixes is recommended without re-running those
  runs, and that a review's `.template/Test-NestedCalls.ps1` run leaves the sites the gate's nested calls check
  exempts as they are; the decision record template and index say how a record amended again keeps each number.
- A package's release notes link the changelog and the `changelog.d/` entries no release section holds yet, each
  only where it exists.
- The repository follows project-template v0.213.1, whose `.template/Test-Readme.ps1` and
  `build/Update-Baseline.ps1` read a project's `IsPackable` through MSBuild, whose `build/Update-PublicApi.ps1`
  exits 0, 1 or 2 by whether its builds pass or lines need a hand edit and adds the `*REMOVED*` line of each
  shipped entry an experimental ID prefix replaces, whose CI runs no second README layout check, since
  `build/dod.ps1` runs it, and whose decision records say how an issue that waits on an event opens and how the
  default-branch check reads workflow triggers and stops the line
  ([ADR-0913](docs/decisions/project-template/0913-a-new-projects-landing-section-starts-with-merge-auto.md),
  [ADR-0914](docs/decisions/project-template/0914-an-issue-that-waits-on-an-event-no-issue-tracks-opens-with-a-waits-on-callout.md),
  [ADR-0915](docs/decisions/project-template/0915-the-evals-federation-rule-matches-the-repositorys-immutable-oidc-subject.md),
  [ADR-0916](docs/decisions/project-template/0916-a-public-roadmap-links-a-private-epics-public-issues-never-the-epic.md),
  [ADR-0917](docs/decisions/project-template/0917-the-default-branch-check-reads-workflow-triggers-without-a-package.md),
  [ADR-0918](docs/decisions/project-template/0918-the-default-branch-check-prints-its-state-and-one-line-per-finding.md),
  [ADR-0919](docs/decisions/project-template/0919-a-default-branch-check-that-cant-run-stops-the-line.md)).

### Removed

- `build/Assert-BeaconDecisions.ps1` and its test, `build/Test-AssertBeaconDecisions.ps1`, which the site's build
  replaces ([#93](https://github.com/NCodeGroup/Randomness/issues/93)).

## [1.5.0] - 2026-12-14

### Added

- The drand adapter verifies rounds of drand's default chain as the beacon `drand-default`, which
  `AddDrandDefaultChainBeacon()` registers beside the quicknet beacon `drand` or on its own, sharing the
  `RandomnessBeacons:Drand` settings, relays and named client: each round's signature, a point of G2 over the SHA-256
  of the previous round's signature and the round number, hashed to G2 as RFC 9380 `BLS12381G2_XMD:SHA-256_SSWU_RO_`
  specifies, must verify against the chain's group public key, pinned with the chain's hash, genesis time and period
  in `DrandDefaultChain`
  ([#42](https://github.com/NCodeGroup/Randomness/issues/42),
  [ADR-1020](docs/decisions/1020-drands-default-chain-is-a-beacon-of-its-own-beside-quicknet-and-evmnet-is-left-out.md)).
- `new DrandRoundVerifier(chainHash)` verifies a saved round of the chain a hash names, quicknet or the default chain,
  without the network, and `DrandRounds.RoundAt(chainHash, time)` and `DrandRounds.TimeOf(chainHash, round)` give
  either chain's schedule
  ([#42](https://github.com/NCodeGroup/Randomness/issues/42),
  [ADR-1020](docs/decisions/1020-drands-default-chain-is-a-beacon-of-its-own-beside-quicknet-and-evmnet-is-left-out.md),
  [ADR-1022](docs/decisions/1022-the-drand-round-due-at-a-time-is-computed-by-the-drand-package-and-the-core-gains-no-lookup-by-time.md)).

### Fixed

- Registering the drand beacons with one configuration section, such as `AddDrandBeacon(section)` twice or with
  `AddDrandDefaultChainBeacon(section)`, binds it once, even when each registration gets the section from a
  `GetSection` call of its own, so `DrandBeaconOptions.Mirrors` lists each configured relay once
  ([#42](https://github.com/NCodeGroup/Randomness/issues/42)).
- A quicknet round whose signature encodes an x coordinate with no point on the curve is reported as not a point of
  G1, by the beacon and by `DrandRoundVerifier`, instead of as data that cannot be read
  ([#42](https://github.com/NCodeGroup/Randomness/issues/42)).

## [1.4.0] - 2026-12-14

### Added

- `DrandRounds.RoundAt` gives the drand quicknet round due at a time, the last round due at or before it, and
  `DrandRounds.TimeOf` the time a round is due, so a draw can commit to a drand round by its time and fetch it as any
  round by number; the guide to running a public draw shows how
  ([#41](https://github.com/NCodeGroup/Randomness/issues/41),
  [ADR-1022](docs/decisions/1022-the-drand-round-due-at-a-time-is-computed-by-the-drand-package-and-the-core-gains-no-lookup-by-time.md)).

## [1.3.0] - 2026-12-14

### Added

- The drand beacon fails over between drand's relays: it asks `BaseAddress` first, then the relays of the
  `RandomnessBeacons:Drand:Mirrors` setting, by default `DrandDefaults.Mirrors` (`https://api2.drand.sh/`,
  `https://api3.drand.sh/` and `https://drand.cloudflare.com/`), one at a time, and returns the first round that
  verifies, so a relay that is down, slow, lagging or serving data that fails verification costs one attempt
  ([#40](https://github.com/NCodeGroup/Randomness/issues/40),
  [ADR-1021](docs/decisions/1021-drand-relays-are-tried-in-order-and-any-answer-short-of-a-verified-round-moves-to-the-next.md)).

### Changed

- The drand beacon's named client, `DrandDefaults.HttpClientName`, gives each relay one attempt of 5 seconds and a
  circuit breaker of its own instead of three attempts within 25 seconds; a fetch that no relay serves has an
  `AggregateException` of each relay's failure as its inner exception; and a host that lets only some hosts out
  names its relays in `BaseAddress` and `Mirrors`, or sets `Mirrors` to `[]` to ask `BaseAddress` alone
  ([#40](https://github.com/NCodeGroup/Randomness/issues/40),
  [ADR-1021](docs/decisions/1021-drand-relays-are-tried-in-order-and-any-answer-short-of-a-verified-round-moves-to-the-next.md)).

## [1.2.0] - 2026-12-14

### Added

- Decision records for the drand adapter: drand's default chain as a beacon of its own beside quicknet, with evmnet
  left out
  ([ADR-1020](docs/decisions/1020-drands-default-chain-is-a-beacon-of-its-own-beside-quicknet-and-evmnet-is-left-out.md));
  failover between drand's relays
  ([ADR-1021](docs/decisions/1021-drand-relays-are-tried-in-order-and-any-answer-short-of-a-verified-round-moves-to-the-next.md));
  and the round due at a time
  ([ADR-1022](docs/decisions/1022-the-drand-round-due-at-a-time-is-computed-by-the-drand-package-and-the-core-gains-no-lookup-by-time.md))
  ([#39](https://github.com/NCodeGroup/Randomness/issues/39)).
- `./build/gate.ps1` checks that each decision link of the beacon matrix's data shows its record's number and title,
  with `build/Assert-BeaconDecisions.ps1` ([#83](https://github.com/NCodeGroup/Randomness/issues/83)).
- `NCode.Randomness`, `NCode.Randomness.Curby`, `NCode.Randomness.Nist` and `NCode.Randomness.Drand` are trimmable and
  native AOT compatible: each sets `IsTrimmable` and `IsAotCompatible`, builds with no trim or AOT warning and binds its
  configuration section with the configuration binding source generator, so an application that publishes with trimming
  or `PublishAot` can use them. A smoke application, `tests/NCode.Randomness.AotSmoke`, runs every package under
  `PublishAot`, and `./build/Test-Aot.ps1`, which CI runs, publishes and runs it
  ([ADR-1023](docs/decisions/1023-the-four-packages-are-trim-and-native-aot-compatible-and-a-published-smoke-application-proves-it.md)).
- A guide, [Publish with trimming or native AOT](https://randomness.ncode.io/guides/publish-with-native-aot/), shows
  what to set in an application and what to watch for.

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
- The repository follows project-template v0.166.0, whose
  `.template/Publish-Release.ps1 -Notes <version> -OutFile <file>` writes a release's notes from the changelog and
  the entry files in `changelog.d/`
  ([ADR-0087](docs/decisions/project-template/0087-notes-come-from-publish-release-and-release-none-folds-every-entry-file.md)).
- The repository follows project-template v0.167.1, whose `/run-epic` asks once whether to run one pass or run on
  autopilot, and whose `/ship-plan`, `/run-issues` and `/run-feedback` land a pull request that merged the default
  branch in with a merge commit or a squash, never by rebasing
  ([ADR-0088](docs/decisions/project-template/0088-the-epic-runner-asks-once-whether-to-run-one-pass-or-run-on-autopilot.md),
  [ADR-0089](docs/decisions/project-template/0089-a-pull-request-holding-a-merge-of-the-default-branch-never-lands-by-rebasing.md)).
- The repository follows project-template v0.173.0, whose Claude Code settings turn auto memory off, so a lesson no
  change in hand can hold goes into an issue, whose planning commands stop on a story a `/run-epic` run holds, and
  whose `.template/Test-MergeGate.ps1 -Landing -PullRequest <number>` counts the approver's approval of the head
  where its secret can't be read; `CONTRIBUTING.md` and `AGENTS.md` name PowerShell 7.6 or later, which the
  template's scripts require
  ([ADR-0090](docs/decisions/project-template/0090-claude-codes-auto-memory-is-off-and-a-lesson-no-change-holds-is-an-issue.md),
  [ADR-0091](docs/decisions/project-template/0091-the-landing-check-counts-the-approvers-approval-of-the-head-where-its-secret-cant-be-read.md)).
- The repository follows project-template v0.175.0, whose commands, prompts and agents end by filing what their run
  taught as issues, a problem with the template's own text in the repository the Landing section's new
  `template-feedback` line names, whose plans file a follow-up in the repository whose files it changes, and whose
  update names a package's `Description` or `PackageTags` only when the build lost it
  ([ADR-0092](docs/decisions/project-template/0092-every-command-files-the-problems-and-lessons-of-its-run-as-issues.md),
  [ADR-0093](docs/decisions/project-template/0093-a-follow-up-is-filed-in-the-repository-whose-files-it-changes.md),
  [ADR-0158](docs/decisions/project-template/0158-package-metadata-drift-names-only-lost-metadata.md)).
- The documentation site builds with NCodeGroup/docs v0.19.0, whose toolchain installs its packages with pnpm, and
  `build/site.mjs` and `CONTRIBUTING.md` name its pnpm commands, `pnpm install --frozen-lockfile` and
  `pnpm run browser`, for building the site locally
  ([#62](https://github.com/NCodeGroup/Randomness/issues/62),
  [ADR-1015](docs/decisions/1015-the-documentation-site-is-narrative-guides-built-by-a-shared-toolchain-outside-this-repository.md)).
- The repository follows project-template v0.181.0, whose `build/dod.ps1` checks the Markdown links in a `Markdown`
  stage when Node.js is on `PATH`, as CI's Markdown checks job does, whose commands recommend a merge only once every
  check run on a pull request's head has passed and write `- Files: none` for a plan step that changes no file, and
  whose decision records let the maintainer's word in a filter run's session authorize protected paths and set the
  stack of a web frontend and of a documentation site
  ([ADR-0094](docs/decisions/project-template/0094-a-maintainers-word-in-the-session-authorizes-protected-paths-in-a-filter-run.md),
  [ADR-0095](docs/decisions/project-template/0095-a-web-frontend-uses-typescript-react-and-mui-and-a-documentation-site-uses-starlight.md)).
- The documentation site is laid out on the NCodeGroup/docs v0.23.0 library master page: the toolchain draws the
  landing page's hero, with the `dotnet add package NCode.Randomness` command, its sections, the package's badges,
  "Find your situation" and the API map, every top-level group of the navigation stays open, and the site keeps only
  its pages, samples, settings and the drawings it alone has
  ([#65](https://github.com/NCodeGroup/Randomness/issues/65),
  [ADR-1015](docs/decisions/1015-the-documentation-site-is-narrative-guides-built-by-a-shared-toolchain-outside-this-repository.md)).
- The repository follows project-template v0.191.0, whose workflow plans on Opus and runs every other stage on
  Sonnet, whose runs watch their pull requests and fix the conflicts, failing checks and review feedback that hold
  them back, whose `dotnet pack` fails with `PT0205` on a packable project without a description of its own, whose
  release plans from 1.0.0 on run `./build/Update-PublicApi.ps1 -Release`, whose baseline raise writes again the
  suppressions a new major version needs and closes the raises a newer one replaces, and whose follow-ups only a
  person can do are filed with the `needs-person` label
  ([#68](https://github.com/NCodeGroup/Randomness/issues/68),
  [ADR-0096](docs/decisions/project-template/0096-a-regenerated-copy-counts-as-its-source-and-a-filter-run-stops-on-its-own-protected-paths.md),
  [ADR-0097](docs/decisions/project-template/0097-planning-runs-on-opus-and-every-other-stage-on-sonnet.md),
  [ADR-0098](docs/decisions/project-template/0098-runs-watch-their-pull-requests-fix-what-blocks-them-and-run-independent-work-side-by-side.md),
  [ADR-0099](docs/decisions/project-template/0099-epic-workers-reach-their-storys-repositories-and-person-only-work-stays-off-the-epic.md),
  [ADR-0204](docs/decisions/project-template/0204-a-package-that-publishes-the-sdks-default-description-is-named.md),
  [ADR-0205](docs/decisions/project-template/0205-a-package-without-a-description-of-its-own-fails-its-pack.md)).
- The documentation site's entry and use cards are drawn flat, with a hairline edge and no shadow, as NCode Brand
  draws a card, and its components read no token NCode Brand has retired, so the site builds with a toolchain that
  vendors NCode Brand 0.25.0 ([#71](https://github.com/NCodeGroup/Randomness/issues/71)).
- The repository follows project-template v0.203.0, whose plans record each issue they complete and the work only
  a CI run can do, whose runs re-run each failed check once before judging it and ask NCode Review for a review
  after answering one of its findings, whose `protected:yes` word authorizes protected paths from the start, whose
  `required_checks` and `mutable_releases` answers record more of the repository's settings, and whose merge gate
  counts a merge queue that merges one pull request at a time; its review workflow runs NCode Review v1.8.0
  ([ADR-0900](docs/decisions/project-template/0900-the-templates-every-project-records-continue-from-0900.md),
  [ADR-0901](docs/decisions/project-template/0901-a-protected-yes-word-in-the-request-authorizes-protected-paths-from-the-start.md),
  [ADR-0902](docs/decisions/project-template/0902-the-shipped-commands-improve-through-measured-changes-to-their-text.md),
  [ADR-0903](docs/decisions/project-template/0903-a-repositorys-answers-record-every-setting-the-baseline-takes-for-it.md),
  [ADR-0904](docs/decisions/project-template/0904-a-public-repository-merges-through-a-merge-queue-and-a-high-churn-file-takes-the-paved-path.md)).
- The repository follows project-template v0.205.0, whose commands run each stage on a general-purpose subagent
  when a session can't start the repository's custom agents, whose `/ship-plan` waits for a release workflow run
  still going on the merge commit before it tags or publishes, whose planning commands bring a plan branch up to
  the default branch before they read code, and whose `/address-feedback` answers a review bot's finding that asks
  for no change `Autopilot: not changed`; its Markdown check skips a fenced block indented under a list item, and
  it takes in the template's record of its evals' sign-in to Claude
  ([ADR-0905](docs/decisions/project-template/0905-the-evals-sign-in-to-claude-through-workload-identity-federation.md)).
- `AGENTS.md`'s Landing section says `pre-release: tracked`, as the project has released 1.0.0 and 1.1.0, so
  reviews and agents read the changelog as one that tracks every change, not as a pre-release catalog
  ([#67](https://github.com/NCodeGroup/Randomness/issues/67),
  [ADR-0015](docs/decisions/project-template/0015-a-pre-release-project-describes-the-product-as-it-is.md)).
- The changelog has a section for each release from 0.2.0 to 0.5.3, so it covers every release of the packages
  ([#80](https://github.com/NCodeGroup/Randomness/issues/80)).
- The repository follows project-template v0.208.0, whose Copilot skills longer than one read are split into parts in
  their own `references/` folders, whose Claude Code commands `/plan-fable` and `/replan-fable` plan and re-plan on
  Fable for the rare plan that needs very deep thinking, whose `Get-PlanState.ps1` prints `protected-paths` for
  `/ship-plan`, whose `/ship-plan` takes the extra instruction `answered`, and whose Best Practices check answers
  `dynamic_analysis_unsafe` by looking for `unsafe` code
  ([ADR-0906](docs/decisions/project-template/0906-a-shipped-skill-longer-than-one-read-is-split-into-parts-in-its-own-folder.md),
  [ADR-0907](docs/decisions/project-template/0907-a-split-skills-files-keep-within-a-read-limit-and-a-split-proves-its-text-unchanged.md),
  [ADR-0908](docs/decisions/project-template/0908-a-person-starts-plan-fable-and-replan-fable-to-plan-on-fable.md)).
- The beacon matrix on the documentation site shows each beacon's decision as `ADR-<number>: <title>`, and the site
  is built with NCodeGroup/docs v0.27.0, which shows a decision record's title on each link to it from a page
  ([#83](https://github.com/NCodeGroup/Randomness/issues/83)).
- `AGENTS.md` asks for Markdown files with LF line endings and a line break after the last line, which the gate's
  README samples check needs ([#70](https://github.com/NCodeGroup/Randomness/issues/70)), and says how a session
  whose shell has no Node.js on `PATH` gets it for the site's commands
  ([#73](https://github.com/NCodeGroup/Randomness/issues/73)).
- `AddBeacon<TBeacon>()` declares that the public constructors of `TBeacon` are kept when an application trims or
  compiles ahead of time. A call with a concrete beacon type needs no change, and one from a generic method whose type
  argument has no annotation gets the trim warning IL2091
  ([ADR-1023](docs/decisions/1023-the-four-packages-are-trim-and-native-aot-compatible-and-a-published-smoke-application-proves-it.md)).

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

[unreleased]: https://github.com/NCodeGroup/Randomness/compare/v1.6.0...HEAD
[1.6.0]: https://github.com/NCodeGroup/Randomness/compare/v1.5.0...v1.6.0
[1.5.0]: https://github.com/NCodeGroup/Randomness/compare/v1.4.0...v1.5.0
[1.4.0]: https://github.com/NCodeGroup/Randomness/compare/v1.3.0...v1.4.0
[1.3.0]: https://github.com/NCodeGroup/Randomness/compare/v1.2.0...v1.3.0
[1.2.0]: https://github.com/NCodeGroup/Randomness/compare/v1.1.0...v1.2.0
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
