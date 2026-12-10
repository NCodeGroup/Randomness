### Changed

- The repository follows project-template v0.203.0, whose plans record each issue they complete and the work only
  a CI run can do, whose runs re-run each failed check once before judging it and ask NCode Review for a review
  after answering one of its findings, whose `protected:yes` word authorizes protected paths from the start, whose
  `required_checks` and `mutable_releases` answers record more of the repository's settings, and whose merge gate
  counts a merge queue that merges one pull request at a time; its review workflow runs NCode Review v1.8.0
  ([ADR-0900](docs/decisions/project-template/0900-the-templates-every-project-records-continue-from-0900.md),
  [ADR-0901](docs/decisions/project-template/0901-a-protected-yes-word-in-the-request-authorizes-protected-paths-from-the-start.md),
  [ADR-0902](docs/decisions/project-template/0902-the-shipped-commands-improve-through-measured-changes-to-their-text.md),
  [ADR-0903](docs/decisions/project-template/0903-a-repositorys-answers-record-every-setting-the-baseline-takes-for-it.md),
  [ADR-0904](docs/decisions/project-template/0904-a-public-repository-merges-through-a-merge-queue-and-a-high-churn-file-takes-the-paved-path.md)).
