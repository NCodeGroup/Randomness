### Changed

- The repository follows project-template v0.252.0, whose agent instructions reach each tool once: `AGENTS.md` names the files under `.github/instructions/` without importing them, and Claude Code reads them through `.claude/rules/` ([ADR-0970](docs/decisions/project-template/0970-each-agent-tool-loads-each-instruction-file-once.md)).
- Copilot CLI starts in this repository with its long context tier, through `.github/copilot/settings.json` ([ADR-0972](docs/decisions/project-template/0972-a-repository-that-names-copilot-clis-model-names-its-context-tier-too.md)).
- The gate's nested calls check also fails an anonymous object, `new { ... }`, in a call's argument.
