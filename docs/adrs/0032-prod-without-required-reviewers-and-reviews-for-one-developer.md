# 0032. Prod without required reviewers, and no required review while one developer works on an app

- Status: Proposed
- Date: 2026-12-02
- Drafted with AI assistance; a person must review it before it is accepted.
- Amends [0013](0013-cloud-run-behind-the-platform-gateway.md) and [0014](0014-build-once-deploy-after-green-ci.md). Deviates from standards 06.1 and 06.4.

## Context

Standard 06.4 says production deploys go through a GitHub environment `prod` with required reviewers, so a person approves a
known artifact. ADR 0014 built `deploy.yml` on that: `deploy-prod` waits for the approval of `prod`. Standard 06.1 says `main`
needs at least one approving review.

bcc-core, the first app made from the template, found on its first sandbox deploy that:

- The organization's GitHub plan does not offer required reviewers (or wait timers) on environments in private repositories.
  Setting them answers "Please ensure the billing plan supports the required reviewers protection rule". bcc-ateam,
  bcc-service-portal, orginn and bcc-vote have no reviewers on `prod` either.
- `deploy-prod` ran on the first deploy, before prod was provisioned. GitHub created the `prod` environment without any
  protection, and the job failed on `fromJSON(vars.PROPS)` of the empty environment ("Error reading JToken").
- An app often starts with one developer, and GitHub does not let an author approve their own pull request, so a ruleset that
  requires one approval blocks every merge.

## Decision

- **`deploy-prod` is off until the repository variable `DEPLOY_PROD` is `true`.** It is set when prod is provisioned (first-deploy
  runbook). A skipped job does not create the `prod` environment, and the deploy run stays green before prod exists.
- **The template's default is automatic promotion without an approval step.** Once `DEPLOY_PROD` is on, every green sandbox
  deploy goes on to prod with the same tarball and stops if the digest differs, as in ADR 0014. The `prod` environment only
  allows `main` (a deployment branch policy, which the plan offers), and the pull request and the sandbox smoke test are the gates.
- **Each app confirms or changes the default in its own ADR** before go-live: keep it (as bcc-core did in its ADR 0034), or move
  `deploy-prod` into a `workflow_dispatch` workflow that takes the sandbox digest (as bcc-service-portal's `promote-to-prod.yml`),
  so starting it is the approval. When the plan offers required reviewers, add them to `prod`; `deploy.yml` needs no change.
- **The `main` ruleset requires 0 approving reviews while one developer works on the repository**, and 1 from the moment there is
  a second. Everything else in it stays (pull requests only, `ci` required and up to date, no force push or deletion, admin
  bypass for pull request merges only). [Repository settings](../development/repository-settings.md) has the full shape.

## Consequences

| | |
|---|---|
| Positive | A new app can merge and deploy with one developer. The first deploy no longer creates an unprotected `prod` or fails on it. |
| Negative | No person approves a prod deploy unless the app chooses a manual promotion. With one developer, nobody but the author reads a change before it reaches `main`. A bad change is undone by a traffic rollback ([runbook](../runbooks/rollback.md)) or a revert. |
| Follow-up | Go-live checks that the app recorded its promotion choice and that the ruleset requires a review once two people work on it ([go-live](../runbooks/go-live.md)). |

## Alternatives considered

- **Manual promotion as the template default.** It keeps a human gate, but every release of every new app gets a manual step,
  before any app has users in prod. It stays the documented alternative.
- **Keep one required approval and merge with the admin bypass.** Every merge would be a bypass, which hides the cases where a
  bypass is meant to be the exception.
- **A paid plan with required reviewers.** Outside the repository's control.
