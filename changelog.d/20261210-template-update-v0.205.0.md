### Changed

- The repository follows project-template v0.205.0, whose commands run each stage on a general-purpose subagent
  when a session can't start the repository's custom agents, whose `/ship-plan` waits for a release workflow run
  still going on the merge commit before it tags or publishes, whose planning commands bring a plan branch up to
  the default branch before they read code, and whose `/address-feedback` answers a review bot's finding that asks
  for no change `Autopilot: not changed`; its Markdown check skips a fenced block indented under a list item, and
  it takes in the template's record of its evals' sign-in to Claude
  ([ADR-0905](docs/decisions/project-template/0905-the-evals-sign-in-to-claude-through-workload-identity-federation.md)).
