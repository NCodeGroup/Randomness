### Changed

- The repository follows project-template v0.238.0, whose planning, review and landing commands take many fixes, and whose plan format lets a plan hold its pull request for a person's check ([ADR-0943](docs/decisions/project-template/0943-a-plan-can-hold-its-pull-request-for-a-persons-check.md)).
- A new `Code review pin` job in `.github/workflows/code-review-pin.yml` loads the NCode Review release that each pull request pins, so a release whose action file doesn't load can't merge itself ([ADR-0944](docs/decisions/project-template/0944-a-pin-update-of-ncode-review-loads-the-release-before-it-merges.md)).
