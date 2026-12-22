### Changed

- The repository follows project-template v0.234.0, whose planning, review and landing commands take many fixes,
  whose `.template/` scripts read a relative `-TemplateClone`, fail on a malformed plan edit, retry a failed
  repository read while publishing a release and take a comma-separated `-Path`, and whose decision records say
  how an outside plan finds its target and how the baseline turns off approval settings that block every merge
  ([ADR-0925](docs/decisions/project-template/0925-an-outside-plans-target-is-the-repository-that-holds-the-storys-files.md),
  [ADR-0926](docs/decisions/project-template/0926-the-baseline-turns-off-approval-settings-that-block-every-merge-in-a-ruleset-of-the-owners.md)).
- Pull requests are reviewed by NCode Review v1.9.0.
- `docs/api-compatibility.md` says how a local pack proves the package validation baseline and how a restore
  recovers from NU1102 right after a release reaches nuget.org.
