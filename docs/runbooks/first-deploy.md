# First deploy of an environment

The one-time steps to get an application made from the template running in a new environment (`sandbox` first, then `prod`). After this, every green push to `main` that changes something deployable (not only docs or tests) deploys by itself ([ADR 0014](../adrs/0014-build-once-deploy-after-green-ci.md)). The design is in [ADR 0013](../adrs/0013-cloud-run-behind-the-platform-gateway.md). Two names appear below. `<slug>` is the slug `scripts/init-app.ps1` was given (`vote`; `template` before it has run). `<app>` is Terraform's app name, `bcc-<slug>` (`app` in `infra/main.tf`, for example `bcc-vote`): resource names, secret ids and the gateway route file all use `<app>`, never the bare slug.

## Variables and secrets

| Name | Kind and scope | Who sets it |
|---|---|---|
| `GCP_WIDPP_ID_DEV`, `GCP_WIDPP_ID_PROD` | Org variables: the workload identity providers | The platform team. Visible to repositories in the organization |
| `OTEL_EXPORTER_OTLP_ENDPOINT_DEV`, `OTEL_EXPORTER_OTLP_ENDPOINT_PROD` and the secrets `OTEL_EXPORTER_OTLP_AUTH_KEY_DEV`, `OTEL_EXPORTER_OTLP_AUTH_KEY_PROD` | Org variables and secrets: the BCC monitoring collector ([ADR 0026](../adrs/0026-telemetry-export-through-the-bcc-monitoring-collector.md)) | The platform team. If one is missing the workflows pass it empty and no telemetry arrives |
| `PROPS`, `GCP_PROJECT_ID`, `GCP_REGION` and the state-backend variables `AZURE_*` | Environment variables of `sandbox`, `prod` and `dev` | The landing zone, in step 2. Do not edit them |
| `APP_BASE_URL` | Environment variable of `sandbox` and `prod`: `https://<host>` of the gateway | By hand, in step 6, before the first deploy of the environment. Required for `sandbox` and `prod`: ingress is internal from the start, so the runner cannot reach the `run.app` URL, and the smoke test fails with an error when it is empty |
| `ALERT_EMAILS_SANDBOX`, `ALERT_EMAILS_PROD` | Repository variables: a JSON list such as `["ops@example.org"]` | By hand. `alert_emails` is empty when unset, and prod refuses an empty list |
| `OIDC_CLIENT_SECRET` | Environment secret of `sandbox` and `prod`: the BCC Signon client secret of that environment | By hand, in step 3. The apply stops while it is empty and Signon is on |
| `ENTRA_CLIENT_SECRET` | Environment secret of `sandbox` and `prod`, only where Entra is on | By hand, in step 3 |
| `DEPLOY_PROD` | Repository variable: `true` turns on the `deploy-prod` job of `deploy.yml` | By hand, once prod is provisioned (see [Later](#later)). Until then the job is skipped |

## 1. GitHub environment

In the repository settings, create the environments `sandbox` and `prod`. The landing zone writes their variables into them, and the deploy jobs run in them. Limit the deployment branches of both to `main`: the workload identity binding trusts the environment name. Create `prod` yourself, with that limit, rather than letting a workflow create it: GitHub creates a missing environment without protection when a job first names it. The environments `dev` (previews) and `preview` (deployment records) are described in [repository settings](../development/repository-settings.md).

**No approval step for prod.** Standard 06.4 asks for required reviewers on `prod`. The organization's GitHub plan does not offer them for private repositories (the API answers "Please ensure the billing plan supports the required reviewers protection rule"), so `deploy-prod` cannot wait for an approval. The template deploys to prod automatically once `DEPLOY_PROD` is on ([0032](0032-prod-without-required-reviewers-and-reviews-for-one-developer.md)). Confirm or change that in an ADR of the app before go-live:

- **Automatic** (bcc-core, its ADR 0034): keep `deploy-prod` in `deploy.yml`. Every green sandbox deploy goes on to prod; the pull request review and the sandbox smoke test are the gates.
- **Manual promotion** (bcc-service-portal, `promote-to-prod.yml`): move the `deploy-prod` job into a `workflow_dispatch` workflow that takes the sandbox digest. Starting it is the approval.

If the plan later offers required reviewers, add them to `prod`; `deploy.yml` needs no change for that.

## 2. Provision the project

Run **Provision Project** (`provision-project.yml`) with `environment: sandbox`, first with `action: plan`, then `apply`. It creates the GCP project for `<app>`, the Terraform state, `sa-gha-cicd` with its federation binding to this repository's `sandbox` environment, a database on the platform's shared Cloud SQL instance (`use-shared-db: true`, [ADR 0015](../adrs/0015-shared-platform-postgres-with-iam-auth.md)), and the environment variables listed above.

Check that `PROPS` now has `shared_db.db_name`, `shared_db.connection_name` and `shared_db.admin_group_id`. The schema step in `deploy.yml` hands the created objects to the database's owner role (`REASSIGN OWNED`, [ADR 0016](../adrs/0016-schema-applied-by-a-deploy-step.md)); the landing zone creates the database and its owner role both named `${project_name}-${env}` and grants the role to the access group.

The workflow has to be on `main` before it can be run. If the deploy workflow runs on `main` before the project exists, it fails at the Terraform step; re-run it after this step.

## 3. Set up sign-in

The app signs users in through BCC Signon (Auth0) with a confidential client ([ADR 0019](../adrs/0019-bff-sign-in-with-bcc-signon.md)), through Microsoft Entra ID, or both ([ADR 0031](../adrs/0031-entra-id-sign-in-next-to-bcc-signon.md)). Sandbox and prod have Signon on and Entra off until `entra_by_environment` is filled in. Do this before the first deploy; the apply fails on purpose while the client id of a provider that is on, or its secret, is missing, and when no provider is on.

The BCC Signon steps come first; the Entra steps follow under [Entra ID](#entra-id-optional).

**Client.** In BCC Signon create a client for the environment:

| Setting | Sandbox value |
|---|---|
| Type | Regular web application, confidential (client secret) |
| Allowed callback URL | `https://<host>/signin-oidc` |
| Allowed logout URL | `https://<host>/` |
| Back-channel logout URL | `https://<host>/auth/backchannel-logout` |
| Scopes | `openid profile` (no `offline_access`) |
| Claims | `https://login.bcc.no/claims/personUid` must be in the ID token |

`<host>` is the gateway host name of the environment (for example `<slug>.sandbox.bcc.no`). The authority is `https://login.sandbox.bcc.no` for sandbox and `https://login.bcc.no` for prod (already in `oidc_by_environment` in `infra/cloudrun_api.tf`). Ask the platform team whether the client supports PAR; the app uses it when it is available.

**Client id.** The client id is not a secret. Replace `SET-OIDC-CLIENT-ID` for the environment in `oidc_by_environment` in `infra/cloudrun_api.tf` and merge. Until the placeholder is replaced the apply stops with a precondition message.

**Client secret.** Store it as the environment secret `OIDC_CLIENT_SECRET` of `sandbox` (of `prod` for prod): repository settings, Environments, the environment, Add environment secret. `deploy.yml` and `infra.yml` pass it to Terraform, which writes it to Secret Manager as `<app>-oidc-client-secret` (for example `bcc-vote-oidc-client-secret`) with the write-only `secret_data_wo` (`infra/secrets.tf`), so the value is not in Terraform state; only 28 bits of its SHA-256 are, to notice a change. The apply stops with a message while the secret is empty. `read -rs` keeps the value out of the shell history and the terminal:

```bash
read -rs -p "Client secret: " OIDC_CLIENT_SECRET; echo
printf '%s' "$OIDC_CLIENT_SECRET" | gh secret set OIDC_CLIENT_SECRET --env sandbox --repo <owner>/<repo>
unset OIDC_CLIENT_SECRET
```

To rotate: rotate the secret in BCC Signon, update the environment secret, and run **Infrastructure** (`infra.yml`, `apply`) or a deploy. The new version is written before the old one is destroyed, and the next revision reads it (the service reads `latest` at instance start).

### Entra ID (optional)

Do this only for an environment whose users sign in with the BCC Microsoft tenant. Ask the tenant administrator for the registration, or make it yourself with the right to register applications. One registration per environment, never shared.

| Setting | Value |
|---|---|
| Supported account types | Single tenant (accounts in this organizational directory only) |
| Assignment required | Yes, on the enterprise application of the registration (Properties, "Assignment required?"), and assign the staff group or the users. A single-tenant registration otherwise admits every account of the tenant, B2B guests included, and their `tid` is the app's tenant, so the app's tenant check does not exclude them |
| Platform | Web |
| Redirect URI | `https://<host>/signin-entra` |
| Front-channel logout URL | none needed: the app signs out through its own `POST /auth/logout`; Entra has no back-channel logout for it |
| Post-logout redirect URI | `https://<host>/signout-callback-entra` |
| API permissions | the default `User.Read` is enough; the app reads `openid profile` only and stores no email |
| Client secret | create one (certificates are not supported by the app) and copy the value once |

`<host>` is the gateway host name, as for Signon. Then:

1. **Secret.** Store it the same way as the Signon one, as the environment secret `ENTRA_CLIENT_SECRET`; Terraform writes it to `<app>-entra-client-secret` (`infra/secrets.tf`):

   ```bash
   read -rs -p "Entra client secret: " ENTRA_CLIENT_SECRET; echo
   printf '%s' "$ENTRA_CLIENT_SECRET" | gh secret set ENTRA_CLIENT_SECRET --env sandbox --repo <owner>/<repo>
   unset ENTRA_CLIENT_SECRET
   ```

2. **Tenant and client id.** Neither is a secret. Enter the directory (tenant) id and the application (client) id for the environment in `entra_by_environment` in `infra/cloudrun_api.tf` (`{ tenant_id = "...", client_id = "..." }`) and merge. The app takes the authority `https://login.microsoftonline.com/<tenant>/v2.0` and refuses an ID token from another tenant.
3. **Conditional Access.** Entra has no step-up in this app. Create a Conditional Access policy that requires multifactor authentication for this application. An administrator whose ID token has no `mfa` in `amr` gets no session and ends on the second-factor page, so without the policy no Entra administrator can sign in. Whether Entra always sends `amr` is not yet checked in a real tenant ([tech debt](../tech-debt/entra-amr-claim-not-verified-in-a-real-tenant.md)).
4. **Never replace the registration.** The `sub` claim is different for every registration (pairwise), and the app keys an Entra person by it. A new registration gives every Entra person a new person id and so none of their data. Rotate the client secret instead.
5. **First administrator.** Entra has no role the app reads. The first administrator is named in `Auth__BootstrapAdmins`, one string of `<provider>:<id>` entries separated by `,` or `;`: for Entra the person's **object id** (shown in the Entra admin centre under the user; the `sub` is only known after a sign-in), for BCC Signon the `personUid`. The ids belong to real people, so the value is not committed, not in Terraform and not in GitHub: keep it in Secret Manager, created by hand. Take `PROJECT` from `GCP_PROJECT_ID` in the environment:

   ```bash
   PROJECT=<GCP_PROJECT_ID of the environment>
   gcloud secrets create <app>-bootstrap-admins --project "$PROJECT" --replication-policy=automatic
   read -rs -p "Bootstrap admins (entra:<object id>): " BOOTSTRAP_ADMINS; echo
   printf '%s' "$BOOTSTRAP_ADMINS" | gcloud secrets versions add <app>-bootstrap-admins --project "$PROJECT" --data-file=-
   unset BOOTSTRAP_ADMINS
   ```

   Then set `bootstrap_admins_secret_by_environment` for the environment to `true` in `infra/cloudrun_api.tf` and merge; Terraform reads the secret, grants the runtime account access to it and passes it to the service as `Auth__BootstrapAdmins`. A malformed entry stops the service at start (the message names the setting, never the value). Deploy, and have the person sign in: they get the admin role once. After that the list is not consulted for them again, so a revoke on the admin page sticks, and the setting can be turned off (and the secret deleted) once the first administrator has signed in. Further administrators are made on the admin page.

**The collector's key** needs no step: Terraform writes it from the org secret, write-only.

**Data Protection key.** The apply creates the key ring `<app>-<env>` and the key `data-protection` (90-day rotation) in Cloud KMS ([ADR 0021](../adrs/0021-data-protection-keys-in-postgres-with-kms.md)). The key has `prevent_destroy`: Terraform refuses to destroy it, because GCP never fully deletes key rings and keys and the stored Data Protection keys (and so every session) would be lost. A `destroy` of the environment fails on it until it is removed from state on purpose.

## 4. Apply the infrastructure

The gateway route (step 5) needs the backends, and the smoke test of **Deploy** needs the route and `APP_BASE_URL` (step 6). So the order for a new environment is: apply the infrastructure here, then the route, then `APP_BASE_URL`, then the first deploy. Run **Infrastructure** (`infra.yml`, environment `sandbox`, `apply`). A push to `main` before step 6 would fail at the smoke test, after the rollout.

The apply creates Artifact Registry, the runtime service account, shared database access, the Data Protection key, the Pub/Sub topic and subscriptions, the Cloud Scheduler job, the Cloud Run service with the Cloud SQL Auth Proxy sidecar, the assets bucket and the gateway backends. The Artifact Registry cleanup policies start in dry run (`cleanup_policy_dry_run = true` in `infra/artifact_registry.tf`, standard 03.19): the first apply only reports what they would delete. After reading that report in the Cloud Logging audit log of the repository, set it to `false` in a follow-up change.

The first **Deploy** (step 6) then pushes the image, applies the database schema (`db-apply`), uploads the assets and rolls out. Its smoke test expects an anonymous `GET /` to answer 302 to `LOGIN_REDIRECT` in `deploy.yml` (the provider's authorize URL, or `/auth/sign-in` when both providers are on; change it when you turn Entra on) and an anonymous `GET /api/me` to answer 401.

Membership in the database admin group can take a few minutes to reach Cloud SQL. If the schema step fails to log in on the first run, re-run the workflow.

The database starts empty: the seeder only runs locally, in E2E and in previews, so the notes page shows its empty state in sandbox.

The bucket backend grants the load balancer's service agent read access (`grant_object_access`). On a project's first backend bucket that service agent may not exist yet and the apply fails; run **Infrastructure** (`infra.yml`, `apply`) again.

## 5. Gateway route

Only after step 4 has created both backends (standard 26.5): open a PR in `bcc-code/bcc-platform-gateway` that adds `routes/<app>.yaml`. The file name must be Terraform's app name with the `bcc-` prefix (`routes/bcc-vote.yaml`), not the bare slug: it is the `app` input of the gateway-backend modules, and the backends are `bs-<app>-api-<env>` and `bb-<app>-assets-<env>`. Take the project id from `GCP_PROJECT_ID` in the `sandbox` environment.

```yaml
# routes/<app>.yaml
#
# <App> (bcc-code/<repo>). The filename is the `app` input of the gateway-backend modules in that repo's
# infra/gateway_backend.tf.

environments:
  sandbox:
    project_id: <GCP_PROJECT_ID of the sandbox environment>

backends:
  api:
    type: cloud_run # bs-<app>-api-<env>, infra/gateway_backend.tf
  assets:
    type: backend_bucket # bb-<app>-assets-<env>, same file

hosts:
  - name: web
    hostnames:
      sandbox: [<slug>.sandbox.bcc.no]
    # The API serves the SPA shell (index.html), /api and /health. Only the content-hashed bundles come from the bucket,
    # stored under assets/ at the path the SPA requests, so no rewrite.
    default_backend: api
    routes:
      - paths: ["/assets", "/assets/*"]
        backend: assets
```

`sandbox.bcc.no` is a zone the sandbox gateway tier manages, so the DNS record and the certificate follow from the file: a host name in a managed zone needs no CNAME and no other manual DNS step. The platform team runs the gateway plan and apply. The certificate can take a while to become `ACTIVE`. Do not route `/internal/**` through the gateway.

## 6. Point the smoke test at the gateway and deploy

Set `public_hostname_by_environment` in `infra/monitoring.tf` (so the `/health` uptime check exists) and the environment variable `APP_BASE_URL` = `https://<host>` in the `sandbox` environment, then run **Deploy** (`deploy.yml`) manually for `sandbox`, or push to `main`. The smoke test goes through the gateway. Check in the browser that the page loads and its `/assets/*` requests are answered by the bucket (response header `x-goog-*`, or `Age` from the CDN on a repeat).

## 7. Check that ingress is locked to the gateway

Ingress is `INGRESS_TRAFFIC_INTERNAL_LOAD_BALANCER` from the first apply (`api_ingress_by_environment` in `infra/cloudrun_api.tf`, standard 26.7). Check that the `run.app` URL answers 404 from a browser while the gateway hostname works. Pub/Sub push and Cloud Scheduler reach the `run.app` URL from inside the project and keep working ([ADR 0023](../adrs/0023-pubsub-for-internal-messages-and-bcc-pubsub-for-events.md)).

## 8. Check messaging

After the first successful deploy, run the manual checks in the messaging section of [infra/README.md](../../infra/README.md): one durability pass by hand, one message end to end, and a call to `/internal/*` without a token that must answer 401 or 403.

## Later

- For prod: steps 1 to 8 with `prod`, then set the repository variable `DEPLOY_PROD` to `true` so `deploy.yml` runs `deploy-prod` (or, with a manual promotion, run that workflow). Prod infrastructure is not applied by `deploy.yml`: run **Infrastructure** (`infra.yml`, environment `prod`, `apply`) first, and again whenever a release changes `infra/`. The precondition in `infra/cloudrun_api.tf` refuses public ingress there, so prod starts locked to the gateway and its route must exist before its smoke test can pass (set `APP_BASE_URL` first). Prod also needs `ALERT_EMAILS_PROD` and the checklist in [go-live.md](go-live.md). From then on `deploy-prod` pushes the tarball that sandbox ran to the prod registry, stops if the digest differs, and tags a release.
- For previews: the landing zone's `dev` environment and `infra/preview-shared/`, see [pr-previews](../pr-previews.md).
