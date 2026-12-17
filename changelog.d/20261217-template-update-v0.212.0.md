### Changed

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
