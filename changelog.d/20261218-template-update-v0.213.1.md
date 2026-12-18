### Changed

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
