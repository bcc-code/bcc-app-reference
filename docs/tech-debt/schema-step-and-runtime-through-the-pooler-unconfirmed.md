---
title: "The schema step sends DDL through the managed pooler, though a direct path exists on the Shared VPC"
status: open
effort: M
priority: P3
scope: infra
area: deployment
---

# The schema step sends DDL through the managed pooler, though a direct path exists on the Shared VPC

Standard 12.11 says DDL is sent directly, not through the pooler. The schema step in `deploy.yml` runs `db-apply` on a GitHub
runner through the Cloud SQL Auth Proxy, and that path reaches the shared instance's managed connection pooler (transaction
mode). `TemplateMigrations` (`api/BccCode.Template.Api/Configuration/EntityFrameworkConfiguration.cs`) was made to work through
it, and `MigrationsBehindPgBouncerTests` checks that.

**The direct path (confirmed by the platform team).** A project provisioned with `use-shared-network: true`
(`provision-project.yml`, bcc-platform-deploy's `PROVISION_PROJECT_README.md`) is attached to the platform's Shared VPC. The
shared instance's private IP then answers on port 6432 (the managed pooler) and on port 5432 (Postgres, not pooled). `PROPS` gets
`shared_network.network`, `shared_network.subnet`, `shared_db.private_ip` and `shared_db.server_ca_cert`. Example:
bcc-code/bcc-core-api#614 (Cloud Run with Direct VPC egress, `PRIVATE_RANGES_ONLY`, `sslmode=verify-ca` with the server CA
mounted from Secret Manager, IAM user, port 6432 for the app). vote-rewrite has a plan for the same move
(`docs/superpowers/plans/2026-10-29-vpc-database-connection.md`).

**Why it is not done yet.** A GitHub runner cannot join the VPC, so the schema step cannot reach port 5432 from where it runs
today. A direction:

1. Provision with `use-shared-network: true`.
2. Run `db-apply` and `db-assert` inside the VPC: a Cloud Run job from the pushed image (same digest), with Direct VPC egress,
   `Host=<private_ip>;Port=5432;SSL Mode=VerifyCA;Root Certificate=<mounted CA>` and an IAM token as the password. `deploy.yml`
   executes it and waits, then runs `REASSIGN OWNED` the same way.
3. Move the API to the private IP as well (port 6432 for the pooler, or 5432), which can drop the Auth Proxy sidecar.
4. Keep `SearchPathInterceptor`: it is harmless on a direct connection and keeps the pooler path working.

**Also open.** 12.11 asks (SHOULD) for the app's write paths to be tested through a real pooler, and only `db-apply` and
`db-assert` are. A host test whose connection string points at the PgBouncer container in `MigrationsBehindPgBouncerTests` (a note
write, the session store, a Wolverine outbox message) would cover it. The runtime connection already sets `MaxAutoPrepare = 0` and
`NoResetOnClose = true` (`TemplateConnectionString`), and Wolverine's durability pass lock is transaction-scoped
(`UseTransactionScopedDurabilityPassLock` in `TemplateMessaging`), which a transaction pooler supports.
