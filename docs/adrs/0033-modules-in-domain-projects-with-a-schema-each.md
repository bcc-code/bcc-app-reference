# 0033. The modules are in domain projects, each with a Postgres schema of its own

- Status: Proposed
- Date: 2026-12-15
- Drafted with AI assistance; a person must review it before it is accepted.
- Supersedes [0025](0025-one-feature-project-with-a-host-only-api.md): the one feature project becomes three projects. The rest of
  0025 stands: what only the host uses stays in `BccCode.Template.Api`.
- Amends [0027](0027-pr-previews-in-a-preview-project.md): a preview's module schemas are under its own, `pr<N>_<schema>`.
- Follows bcc-core [ADR 0048](https://github.com/bcc-code/bcc-core/blob/main/docs/adrs/0048-three-projects-shared-core-domain-and-features.md)
  and BCC Event Planner ADRs [0006](https://github.com/bcc-code/bcc-event-planner/blob/main/docs/adrs/0006-modules-with-a-schema-each.md)
  and [0010](https://github.com/bcc-code/bcc-event-planner/blob/main/docs/adrs/0010-domain-projects-as-in-bcc-core.md), and the
  BCC system landscape (rules for core systems, 10.12.2026).

## Context

Every BCC core system is built on this template ([0035](0035-core-systems-build-on-this-template.md)), and is one application
with one build and one deploy: a modular monolith. bcc-core and BCC Event Planner tried out how such an application is split
into modules and aligned on it, ahead of the template: three projects below the host, a folder per module laid out by what
each file holds, and in Event Planner a Postgres schema per module and a declared order between the modules. The template had
one feature project with a folder per feature, so an app made from it started with another layout than the core systems it is
meant to look like.

## Decision

- **Three projects below the host, and dependencies point one way: Features → Core → Shared.** The compiler keeps it.

  | Project | Holds |
  |---|---|
  | `BccCode.Template.Shared` | What every module may use and that is no module: the one `TemplateDb` with its migrations, the host's tables, `CallerAccess`, the message markers, the problem types, `BusinessProcess`. It names no module. |
  | `BccCode.Template.Domain.Core` | The modules the others are built on. In the template: `Notes`, the sample. |
  | `BccCode.Template.Domain.Features` | The modules built on them. In the template: `Access` (who signed in, their stored roles, the administrators' pages). `TemplateDomains` lists the domain projects once. |

  `api/Domain.props` holds what the three have in common: the root namespace, the banned APIs and the global usings.
- **A module is a folder of a domain project, with one namespace, `BccCode.Template.<Module>`.** An endpoint that changes
  something is a file in `Commands/`, one that reads in `Queries/`, a message handler in `Handlers/`, and the rest in `Models/`.
  A module with several things people do has an area for each, a folder with those folders in it (`Access/People/Commands/`).
  The module is the OpenAPI tag, so the client has one `<Module>Client`, and the frontend has `src/modules/<module>/<area>/`.
- **A module uses only the modules below it**, declared in `ModulesTests` (`MAY_USE`): Access uses Notes, Notes uses none.
  Reading below is a call; news for a module above is a message, which the module above handles. No save spans two modules.
- **Only the owner adds to, changes or removes from a table.**
- **Each module has a Postgres schema of its own**, named in its `Models/<Module>Db.cs`, through which it reaches its tables
  (`db.Notes`): `TemplateDb` knows no module. The host's tables are in `security`. Wolverine's tables and the migration history
  stay in the base schema (`Persistence:Schema`, `public`). A preview, which has one schema on the shared database, puts the
  module schemas under it: `pr12_notes`, `pr12_access`, `pr12_security`.
- **A message is owned by the module that needs it.** An event says what happened, is named in the past tense and is the
  sender's (`NoteArchivedMessage`, Notes'); any module that may use the sender can handle it. A command asks one module to do one
  thing, is named in the imperative and is the receiver's, even when another module sends it. A lower module that needs one
  above to act publishes its own event, and the module above turns it into its own command.

## Consequences

| | |
|---|---|
| Positive | The same projects, folders and rules as bcc-core and BCC Event Planner, so a person or an agent who knows one finds their way in the others. The compiler keeps the core free of the features and the shared project free of every module; the tests keep the order between modules, the owner of each table, each table's schema and each file's folder. |
| Negative | Three projects and lock files where there was one, and `dotnet ef migrations add` needs `--project api/BccCode.Template.Shared`. Inside a project only the tests keep the modules apart, and they see a `using`, not every read. An extension property cannot be used inside a query expression, so a subquery is written `db.Set<RoleGrant>()`. The migration `MoveTablesToModuleSchemas` is not additive: between the schema step and the rollout of the new revision, the old revision serves traffic and cannot find its tables, so signed-in requests and sign-ins fail for that window, in sandbox and in every app that takes this change into prod; deploy it at a quiet time. It is a roll-forward point: a traffic rollback to a revision older than it fails ([rollback](../runbooks/rollback.md)). A preview's migrations are mapped to its schemas by `ModuleSchemaMigrationsSqlGenerator`, so a raw SQL migration must not name a module's schema. |
| Not done | No database role, connection pool or migration history per module, and no views between modules: the build and its tests keep the rules. A role per schema is worth its plumbing when a second team builds in the same application. No test checks which way a foreign key goes; the template has none across modules. |

## Alternatives considered

- **Keep one feature project with a folder per feature** (0025). Simplest, but an app made from the template would start with
  another layout than the core systems.
- **A project per module.** The strongest boundaries, and a project, a lock file and a registration for every module, against
  standard 01.2.
- **One schema for every table**, as bcc-core has today. Previews need nothing, but nothing shows which module a table belongs
  to, and Event Planner already has a schema per module.
- **A database per preview** instead of a schema prefix. The platform's shared instance gives the app one database, and the CI
  account cannot create more.
