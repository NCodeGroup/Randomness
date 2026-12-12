### Changed

- The repository follows project-template v0.208.0, whose Copilot skills longer than one read are split into parts in
  their own `references/` folders, whose Claude Code commands `/plan-fable` and `/replan-fable` plan and re-plan on
  Fable for the rare plan that needs very deep thinking, whose `Get-PlanState.ps1` prints `protected-paths` for
  `/ship-plan`, whose `/ship-plan` takes the extra instruction `answered`, and whose Best Practices check answers
  `dynamic_analysis_unsafe` by looking for `unsafe` code
  ([ADR-0906](docs/decisions/project-template/0906-a-shipped-skill-longer-than-one-read-is-split-into-parts-in-its-own-folder.md),
  [ADR-0907](docs/decisions/project-template/0907-a-split-skills-files-keep-within-a-read-limit-and-a-split-proves-its-text-unchanged.md),
  [ADR-0908](docs/decisions/project-template/0908-a-person-starts-plan-fable-and-replan-fable-to-plan-on-fable.md)).
