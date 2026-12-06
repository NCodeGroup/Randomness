### Changed

- The repository follows project-template v0.181.0, whose `build/dod.ps1` checks the Markdown links in a `Markdown`
  stage when Node.js is on `PATH`, as CI's Markdown checks job does, whose commands recommend a merge only once every
  check run on a pull request's head has passed and write `- Files: none` for a plan step that changes no file, and
  whose decision records let the maintainer's word in a filter run's session authorize protected paths and set the
  stack of a web frontend and of a documentation site
  ([ADR-0094](docs/decisions/project-template/0094-a-maintainers-word-in-the-session-authorizes-protected-paths-in-a-filter-run.md),
  [ADR-0095](docs/decisions/project-template/0095-a-web-frontend-uses-typescript-react-and-mui-and-a-documentation-site-uses-starlight.md)).
