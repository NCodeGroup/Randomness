### Changed

- The repository follows project-template v0.166.0, whose
  `.template/Publish-Release.ps1 -Notes <version> -OutFile <file>` writes a release's notes from the changelog and
  the entry files in `changelog.d/`
  ([ADR-0087](docs/decisions/project-template/0087-notes-come-from-publish-release-and-release-none-folds-every-entry-file.md)).
