# Adding a module or an area

Part of the `modules` skill ([SKILL.md](../SKILL.md)). Drafted with AI assistance; a person must review it against the code before it is relied on.

## When to create a module

Most new work is a new endpoint in an existing module, or a new area of one. Take the first that fits:

1. **A new endpoint in an existing area** when it is another thing people do with records the area already has.
2. **A new area in an existing module** when its records are saved together with that module's, or it works on the module's tables.
3. **A new module** when all of these hold:
   - It is a thing the system does that none of the modules is for. Its `README.md` can say what it is for in the business's
     words without naming another module's job.
   - It has tables of its own, and no save needs its tables and another module's in the same transaction.
   - It has one place in the order: the modules it uses are below it, and none of them needs to use it back.
4. **The shared project** only for code that every module may use and that is no module's entity. Code only two modules need is
   the lower module's.

Which project a new module goes in:

- **`Domain.Core`** when other modules are built on it and it uses no module of `Domain.Features`: it cannot, as the project has
  no reference to it.
- **`Domain.Features`** otherwise. This is the usual place for a new module.
- **A new domain project** is not a way to add a module: it is an architecture decision, recorded in `docs/adrs/`, and it goes in
  `TemplateDomains`.

A module and an area are named after what the system does, not after a system it talks to (`CmsSync`, not `Cms`), and never like a
folder of the shared project or the host (not `Configuration`, `Persistence` or `Security`).

## Adding a module

Do these in one change. Each names what fails without it.

1. **The folder**, in `Domain.Features` or `Domain.Core`, with a `README.md`: a `# <Module>` heading and a first paragraph.
   `ModulesLayoutTests.Every_module_says_what_it_is_for` fails without it.
2. **The order.** Give the module the modules it may use in `ModulesTests` (`MAY_USE`), and add it to the modules that may use
   it (`Access` uses every module). `Every_module_says_which_modules_it_may_use` fails without it.
3. **`Models/<Module>Db.cs`** with the schema and a set per entity, and the entities with their configurations in that schema.
   `Every_table_is_in_its_modules_schema` fails for a table elsewhere.
4. **The migration** (`dotnet ef migrations add`, as under Commands in [AGENTS.md](../../../../AGENTS.md)) and the database snapshot
   (`node tools/db-snapshot/update.mjs`); `DatabaseSnapshotTests` fails without it.
5. **The endpoints**, each with its `Permission` method or on the allowlist in `PermissionConventionTests`, in `Commands/` and
   `Queries/`. A log class goes in `TemplateLogs`.
6. **`Models/<Module>EventModel.cs`**: the module's domain and a business process for every endpoint and handler
   (the `business-processes` skill). `EventModelTests` fails for one that is in none.
7. **The frontend folder** `src/modules/<module>/` when the module has a page, with its route in `router.ts` and its link in
   `layout/AppTopbar.vue`. `modules.test.ts` fails for a folder without a backend module of the same name.
8. **The generated files.** `pnpm --dir frontend generate` for the OpenAPI document and the client, and the integration tests,
   which rewrite [docs/event-model.md](../../../../docs/event-model.md) and `business-process-examples.json` and fail until they are committed.
9. **The data inventory** when the module holds personal data ([docs/data-protection/data-inventory.md](../../../../docs/data-protection/data-inventory.md)).

A new area in an existing module is steps 5 to 8, with a section in the module's `README.md`.

## What keeps it

| Rule | Kept by |
|---|---|
| Features → Core → Shared | The compiler: the project references |
| A module uses only the modules below it; only the owner writes a table; every table is in its module's schema; every module is in `MAY_USE` | `ModulesTests` |
| An endpoint is in a module; a file is in `Commands/`, `Queries/`, `Handlers/` or `Models/` by what it holds; every file of a module is in its namespace; every module has a `README.md` | `ModulesLayoutTests` |
| Every endpoint has a `Permission` method or is allowlisted | `PermissionConventionTests` |
| Every endpoint and handler is a step of a business process | `EventModelTests` |
| A frontend module and its folders have a backend module and area of the same name | `frontend/src/modules.test.ts` |

The architecture tests are in `api/tests/BccCode.Template.ArchitectureTests/` and need no Docker. Never weaken one to make a build
green: fix the cause, or stop and report.
