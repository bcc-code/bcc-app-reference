# Repository settings

These cannot be set from the repository and are checked by hand when a repository is created from the template (standard 06, 17):

- Branch ruleset "Protect main" on the default branch (a ruleset, not classic branch protection), the shape bcc-ateam and bcc-core
  use: no deletion, no force push, pull requests only, merge commits only (the CI shortcut on `main` needs a merge commit, ADR 0030),
  required check `ci` (the aggregate job of the CI workflow) on a branch that is up to date with `main`. Required approving reviews:
  0 while one developer works on the repository, because GitHub does not let an author approve their own pull request; raise it to 1
  when there is a second ([0032](../adrs/0032-prod-without-required-reviewers-and-reviews-for-one-developer.md)). Repository admins may bypass the ruleset for a pull request merge only, never for a direct push. The `ci`
  job includes the Semgrep `sast` job, so there is no separate code scanning check to require, and no CodeQL (it needs a paid
  licence on a private repository).
- `.github/CODEOWNERS` names a real owner. The template ships the placeholder `@OWNER/TODO-team`, which matches nobody, so no
  review is requested until it is replaced with a team (`@bcc-code/<team>`) or, for a one-person app, a user. Code-owner review is
  not required by the ruleset while one developer works on the repository.
- Secret scanning and push protection on.
- Dependabot alerts on, Dependabot security updates off (dependencies are updated by hand).
- GitHub environments `sandbox`, `prod`, `dev` (for previews, allows PR branches) and
  `preview` (collects the per-PR deployment records). The landing zone writes the variables of `sandbox`, `prod` and `dev`
  ([first-deploy runbook](../runbooks/first-deploy.md)). Limit the deployment branches of `sandbox` and `prod` to `main`: the
  workload identity binding trusts the environment name. Create `prod` by hand before the first deploy: GitHub creates a missing
  environment without protection when a job first names it. Required reviewers (standard 06.4) are not on the organization's plan
  for private repositories, so `prod` cannot gate on an approval; the choice between automatic deploys and a manual promotion is in
  the [first-deploy runbook](../runbooks/first-deploy.md), step 1. `deploy-prod` stays off until the repository variable
  `DEPLOY_PROD` is `true`.
- Actions: allow the reusable workflows `bcc-code/bcc-security-scan` and `bcc-code/bcc-platform-deploy`, and the actions pinned in
  `.github/workflows`.
- The org-level variables and secrets for telemetry (`OTEL_EXPORTER_OTLP_*`) must be visible to the repository.
