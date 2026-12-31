### Added

- `.githooks/commit-msg` refuses a commit whose first line isn't Conventional Commits, `type(scope): description`, once a clone runs `git config core.hooksPath .githooks`; `AGENTS.md` and `CONTRIBUTING.md` give the same rule for pull request titles ([ADR-0978](docs/decisions/project-template/0978-commit-subjects-and-pull-request-titles-follow-conventional-commits.md)).

### Changed

- The repository follows project-template v0.255.0, whose instruction-size check, `node .template/check-instructions.mjs`, runs with the Markdown checks and the Definition of Done ([ADR-0976](docs/decisions/project-template/0976-an-instruction-file-loads-with-the-files-its-rules-govern-within-a-size-limit.md)).
