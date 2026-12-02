---
title: "Whether the schema step has a direct path past PgBouncer, and whether the app's writes are tested through it, is open"
status: needs-decision
decision-by: "the platform team (is there a non-pooled path to the shared Cloud SQL instance for DDL?)"
effort: S
priority: P3
scope: api
area: deployment
---

# Whether the schema step has a direct path past PgBouncer, and whether the app's writes are tested through it, is open

Standard 12.11 says DDL is sent directly, not through the pooler. The shared platform database answered the schema step's
`db-apply` (in `deploy.yml`, through the Cloud SQL Auth Proxy) from PgBouncer in transaction mode, so `TemplateMigrations`
(`api/BccCode.Template.Api/Configuration/EntityFrameworkConfiguration.cs`) was made to work through it and
`MigrationsBehindPgBouncerTests` checks that. Not known yet:

- Whether the platform offers a direct, non-pooled path for DDL (another port or connection name in `PROPS`). If it does, the
  schema step should use it, and the comment and `docs/development/database-and-migrations.md` should say so.
- Whether the app's runtime connection goes through the same pooler. 12.11 also asks (SHOULD) for the app's write paths to be
  tested through a real pooler. Only `db-apply` and `db-assert` are. A host test whose connection string points at the PgBouncer
  container in `MigrationsBehindPgBouncerTests` (a note write, the session store, a Wolverine outbox message) would cover it.
  The runtime connection already sets `MaxAutoPrepare = 0` and `NoResetOnClose = true` (`TemplateConnectionString`).
