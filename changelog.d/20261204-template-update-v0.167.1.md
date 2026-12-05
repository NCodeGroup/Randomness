### Changed

- The repository follows project-template v0.167.1, whose `/run-epic` asks once whether to run one pass or run on
  autopilot, and whose `/ship-plan`, `/run-issues` and `/run-feedback` land a pull request that merged the default
  branch in with a merge commit or a squash, never by rebasing
  ([ADR-0088](docs/decisions/project-template/0088-the-epic-runner-asks-once-whether-to-run-one-pass-or-run-on-autopilot.md),
  [ADR-0089](docs/decisions/project-template/0089-a-pull-request-holding-a-merge-of-the-default-branch-never-lands-by-rebasing.md)).
