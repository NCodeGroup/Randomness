### Changed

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
