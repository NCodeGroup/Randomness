# Architecture Decision Records

How NCode.Randomness records its decisions: one short Markdown file per decision, kept in this folder and changed in
the same pull request as the code it explains.

## When to Write One

Write a record for a non-obvious choice that someone would otherwise question again: a design with real alternatives,
a trade-off that looks wrong without its reasons, or a departure from the project template. The conventions themselves
go in `AGENTS.md` or the instruction files it lists; a record explains why a convention is what it is.
`/analyze-decision` compares the options and writes one, in a worktree of its own, where it lands with the plan that
builds it. Work bigger than one plan starts as a design document in `docs/designs/`, from
[its template](../designs/_template.md), and each of its decisions becomes a record here when its phase lands.

## How to Write One

- Copy [0000-template.md](0000-template.md) to `NNNN-kebab-case-title.md`, starting from `1000`. Numbers below 1000
  are the project template's, in [project-template/](project-template/README.md), so an ADR number names one record
  across both folders. `.template/Test-AdrIndex.ps1` fails a new record numbered below 1000; records the project
  already had keep their numbers.
- Take a number no one else holds. Fetch first, then take the next number above both the highest record numbered 1000
  or more on `origin/<default branch>` and any record an open branch, pull request or worktree is writing. Check again
  after rebasing or merging the default branch, and when the number was taken meanwhile, renumber the file, its title,
  its index row and every link to it. Two records never share a number; `.template/Test-AdrIndex.ps1` fails when they
  do.
- Add the record to the index below, in the same change.

## Statuses

- `Proposed`: the decision is open.
- `Accepted`: the decision holds.
- `Deprecated`: the decision no longer applies, and nothing replaces it.
- `Superseded by NNNN`: a later record replaces it whole.

Never rewrite the decision of an accepted record; fixing a typo or a broken link is fine. A changed decision is a new
record, and the old record's status and index row say so. When the new record changes only part of the old one, the old
one stays `Accepted` with a note, "Accepted (amended by NNNN)", and the new one's index row says "(amends NNNN)". A
record amended again keeps each number in its note, in ascending order, such as "Accepted (amended by 0012 and 0015)",
and an index row whose record both amends one and is amended holds both notes, the amends first. The old record's text
is not edited beyond its status line. A record that one record replaces while another changes the rules it held, in the
same change, names both on its status line and index row, "Superseded by NNNN and MMMM", and drops its "(amended by
NNNN)" note: an earlier amendment stays recorded in the amending record's `Amends:` line and its index row.

## What a Record Is

A record is a decision the project made, not an authority. Where an external standard or current security practice
governs, it wins: a record that conflicts with one is superseded to align with it, never cited to justify the
deviation.

## Writing Rules

- Write every section in the present tense, so it reads the same a year later: what is, and why. Avoid words that
  date it, such as "now", "new", "currently", "previously", "originally", "we decided to change" or "the first
  version"; the history belongs in the commit log and in the records a record supersedes.
- Give a volatile fact (a price, a quota, a limit, a supported version) its source and the date it was read, and mark
  an estimate as an estimate.
- Name a pinned tool, package, action or template version by the file that pins it, such as a workflow or
  `.copier-answers.yml`, never by its version number, so a routine pin bump leaves the record true.
- Keep a record short, and link to the code, issues and records it depends on rather than restating them.

## The Template's Decisions

The project template's own decisions are in [project-template/](project-template/README.md). Template updates replace
that folder. To decide otherwise, write a record here that says "Supersedes: project-template ADR-NNNN" and list the
override in `AGENTS.md`.

## Index

One row per record of NCode.Randomness's own, numbered from 1000; an empty table means it has none. The template's
records are indexed in [project-template/](project-template/README.md).

| ADR | Decision | Status |
| --- | --- | --- |
| [1000](1000-beacon-randomness-is-mixed-into-a-local-generator-and-never-used-alone-for-secrets.md) | Beacon randomness is mixed into a local generator and never used alone for secrets | Accepted |
| [1001](1001-the-secure-generator-is-a-sharded-buffered-hmac-drbg-reseeded-from-the-operating-system.md) | The secure generator is a sharded, buffered HMAC_DRBG reseeded from the operating system | Accepted |
| [1002](1002-beacons-are-adapters-collected-in-the-background-and-an-outage-degrades-never-fails.md) | Beacons are adapters collected in the background, and an outage degrades, never fails | Accepted (amended by 1008) |
| [1003](1003-curby-pulses-are-verified-against-a-pinned-chain-before-any-byte-is-used.md) | CURBy pulses are verified against a pinned chain before any byte is used | Accepted |
| [1004](1004-reproducible-draws-are-a-versioned-specified-algorithm-and-never-a-secure-random.md) | Reproducible draws are a versioned, specified algorithm and never a secure random | Accepted |
| [1005](1005-twine-verification-is-implemented-in-the-adapter-without-an-ipld-dependency.md) | Twine verification is implemented in the adapter without an IPLD dependency | Accepted (amended by 1007) |
| [1006](1006-options-classes-have-setters-for-the-options-pattern.md) | Options classes have setters for the options pattern | Accepted |
| [1007](1007-curby-q-rounds-are-verified-as-curbys-client-verifies-them-and-their-extraction-is-left-to-curby-verify.md) | CURBy-Q rounds are verified as CURBy's client verifies them, and their extraction is left to curby_verify (amends 1005) | Accepted |
| [1008](1008-pulse-staleness-is-judged-per-beacon.md) | Pulse staleness is judged per beacon (amends 1002) | Accepted |
| [1009](1009-nist-pulses-are-verified-against-pinned-certificates-and-their-hash-chain-before-any-byte-is-used.md) | NIST pulses are verified against pinned certificates and their hash chain before any byte is used | Accepted |
| [1010](1010-drand-rounds-are-verified-against-the-pinned-quicknet-key-with-a-managed-bls12-381-library.md) | drand rounds are verified against the pinned quicknet key with a managed BLS12-381 library | Accepted (amended by 1020) |
| [1011](1011-the-generator-is-composed-without-a-host-by-a-builder-over-a-private-service-container.md) | The generator is composed without a host by a builder over a private service container | Accepted |
| [1012](1012-secrets-live-only-in-stack-or-pinned-memory-and-the-packages-take-no-buffer-library-dependency.md) | Secrets live only in stack or pinned memory, and the packages take no buffer library dependency | Accepted |
| [1013](1013-supplied-beacon-documents-are-verified-offline-by-each-beacons-own-checks.md) | Supplied beacon documents are verified offline by each beacon's own checks | Accepted (amended by 1020) |
| [1014](1014-readme-samples-are-compiled-tests-that-markdownsnippets-copies-into-the-readmes.md) | README samples are compiled tests that MarkdownSnippets copies into the READMEs | Accepted |
| [1015](1015-the-documentation-site-is-narrative-guides-built-by-a-shared-toolchain-outside-this-repository.md) | The documentation site is narrative guides, built by a shared toolchain outside this repository | Accepted |
| [1016](1016-site-samples-are-compiled-tests-in-a-project-of-their-own-included-by-key-when-the-site-is-built.md) | Site samples are compiled tests in a project of their own, included by key when the site is built | Accepted |
| [1017](1017-ncodegroup-docs-releases-are-taken-without-a-cooldown-during-the-build-out.md) | NCodeGroup/docs releases are taken without a cooldown during the build-out | Accepted |
| [1018](1018-the-documentation-site-is-published-to-github-pages-from-the-default-branch.md) | The documentation site is published to GitHub Pages from the default branch | Accepted |
| [1019](1019-the-documentation-site-is-served-at-randomness-ncode-io.md) | The documentation site is served at randomness.ncode.io | Accepted |
| [1020](1020-drands-default-chain-is-a-beacon-of-its-own-beside-quicknet-and-evmnet-is-left-out.md) | drand's default chain is a beacon of its own beside quicknet, and evmnet is left out (amends 1010, 1013) | Accepted |
| [1021](1021-drand-relays-are-tried-in-order-and-any-answer-short-of-a-verified-round-moves-to-the-next.md) | drand relays are tried in order, and any answer short of a verified round moves to the next | Accepted |
| [1022](1022-the-drand-round-due-at-a-time-is-computed-by-the-drand-package-and-the-core-gains-no-lookup-by-time.md) | The drand round due at a time is computed by the drand package, and the core gains no lookup by time | Accepted |
| [1023](1023-the-four-packages-are-trim-and-native-aot-compatible-and-a-published-smoke-application-proves-it.md) | The four packages are trim and native AOT compatible, and a published smoke application proves it | Accepted |
