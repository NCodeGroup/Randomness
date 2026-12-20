### Changed

- Decision records 1017, 1018 and 1019 name the title of each decision record their References list links, as
  `.template/check-markdown.mjs` requires of a list item that only links a record.
- `.devcontainer/Dockerfile` says its base image's Ubuntu release comes from its tag, not from the runners'
  ([ADR-0924](docs/decisions/project-template/0924-a-dev-containers-base-names-its-own-ubuntu-release-never-the-runners.md)).
- The repository follows project-template v0.227.0, whose `.template/check-default-branch.mjs` checks the default
  branch for Stop the Line, whose `.template/apply-plan-step.mjs` applies a plan's step to a folder as an executor
  reads it, whose state script prints its computed line as `in-pre-release`, whose plan format and planning,
  review and landing commands take many fixes, and whose decision records say how an outside plan lands in another
  repository, how the baseline gives a ruleset of the owner's the merge gate's queue, how `/plan-fable` sizes the
  work before Fable designs it, how the state script names its pre-release line and how a dev container's base
  names its Ubuntu release
  ([ADR-0920](docs/decisions/project-template/0920-an-outside-plan-commits-in-its-targets-clone-and-lands-through-a-draft-pull-request.md),
  [ADR-0921](docs/decisions/project-template/0921-the-baseline-gives-a-ruleset-of-the-owners-the-merge-gates-queue-merging-as-that-ruleset-allows.md),
  [ADR-0922](docs/decisions/project-template/0922-plan-fable-sizes-the-work-before-fable-designs-it-and-keeps-a-stopped-runs-design-on-the-issue.md),
  [ADR-0923](docs/decisions/project-template/0923-the-state-script-names-its-computed-pre-release-line-in-pre-release.md),
  [ADR-0924](docs/decisions/project-template/0924-a-dev-containers-base-names-its-own-ubuntu-release-never-the-runners.md)).
