# Modules

- Drafted with AI assistance; a person must review it against the code before it is relied on.

What a module is in this repository, when to create one, and how it is laid out. Read it before adding or changing a module or
an area of one, before moving code between modules, and before putting code in the shared project. The other conventions are in
[AGENTS.md](../AGENTS.md); how a business process is declared is in [PROCESSES.md](PROCESSES.md).

Decided in [ADR 0033](../docs/adrs/0033-modules-in-domain-projects-with-a-schema-each.md), as in bcc-core and BCC Event Planner.
The build and the architecture tests keep it; [What keeps it](#what-keeps-it) lists them.

## What a module is

A module is a vertical slice: one thing the system does, with everything that belongs to it. It has its endpoints and message
handlers, its tables in a Postgres schema of its own, its business processes, and its pages in the frontend. Inside a module,
code uses what it needs.

- **A module is a folder of a domain project.** Every folder in a project whose name has `.Domain.` is a module; every other
  project is for something else. `api/BccCode.Template.Domain.Core/` holds the modules the others are built on,
  `api/BccCode.Template.Domain.Features/` the modules built on them.
- **An area is a folder in a module**, named after what people do (`People`), when the module has several such things. A module
  with one has none: its folders are directly in it.
- **A module has one namespace**, `BccCode.Template.<Module>`, for every folder in it. The module is the first segment after the
  root: the OpenAPI tag and the tests read it from there, so the client has one `<Module>Client` per module.

The modules today:

| Project | Module | Schema | Areas | May use |
|---|---|---|---|---|
| `Domain.Core` | `Notes` | `notes` | | none |
| `Domain.Features` | `Access` | `access` | `Users`, `People`, `Stats`, `BusinessProcesses` | Notes |

`Notes` is the template's sample: an app made from the template replaces it with its own modules. `Access` is above every other
module: it answers who has signed in and what is stored about their roles, and the administrators' pages read the other modules.

What is not a module:

- **`api/BccCode.Template.Shared/`**: code that every module may use and that is no module's, in a folder named after its concern
  (`Persistence/`, `Security/`, `Messaging/`, `EventModeling/`), never after a module, or as one file in the root
  (`DomainError.cs`). It holds the one `TemplateDb` with the migrations (`Persistence/Migrations`) and the host's tables
  (`Persistence/HostTables.cs`). It names no module's type.
- **The root of `BccCode.Template.Domain.Features/`**: `TemplateDomains`, which lists the domain projects once for Wolverine, the
  model, the message scan and the business processes, and `TemplateLogs`, which registers every module's log class.
- **`api/BccCode.Template.Api/`**: the host. Sign-in, configuration, Pub/Sub and the clients of other systems; no business logic.

## The rules between modules

- **The project references point one way, and the compiler keeps it:** `Domain.Features` → `Domain.Core` → `Shared`. A module of
  the core cannot name a feature's type or read its tables, and the shared project names no module's type.
- **A module uses only the modules below it** (the table above). The order is declared in `ModulesTests` (`MAY_USE`), which reads
  the `using` lines and fails for a use that goes the wrong way. Between two modules of the same project only that test keeps the
  order.
- **Only the owner adds to, changes or removes from a table.** An endpoint or a handler writes by returning storage actions
  (`Storage.Insert(note)`, `UnitOfWork<T>`), and `ModulesTests` fails for one that names another module's entity. The host's
  tables (`security`) belong to no module: a revoke ends the person's sessions.
- **A foreign key crosses modules only downwards**, from a module to one it uses. No test checks this yet; the template has none.
- **Reading a module below is a call.** A module reads the tables of the modules it uses directly through `db`. The read needs a
  `using` of the owning module, because a module's sets are extension properties (see [The tables](#the-tables)), so
  `ModulesTests` sees it. `Access/Stats` reads the notes this way.
- **News for a module above is a message.** A module says what happened by returning a message from the endpoint or handler that
  made the change: it is stored in the outbox in the same transaction and sent after the commit. A module above reacts in a
  `[WolverineHandler]` in its `Handlers/` folder, in its own transaction. No save spans two modules, and handlers are idempotent.
- **A message is owned by the module that needs it.** An event says what happened, is named in the past tense and is the
  sender's (`NoteArchivedMessage`, Notes'). A command asks one module to do one thing, is named in the imperative and is the
  receiver's, even when another module sends it. A lower module that needs one above to act publishes its own event, and the
  module above turns it into its own command. A message goes in the `Models/` folder of its owner.
- **A module asks a module above before a change it may refuse** with a message of its own, named after what is about to happen,
  sent with Wolverine's `InvokeAsync` before it saves; the module above answers in a handler that only reads. The template has
  none yet; Event Planner's `EventRescheduling` is one.
- **Code that two modules share belongs to the lower one**, which the other may use. An entity stays in the module that owns it
  when other modules use it.
- **A type of a lower project that a higher one uses is `public`.**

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

## How a module is laid out

```
api/BccCode.Template.Domain.Features/Access/
  README.md                       what the module is for, then a section per area
  Models/                         the rest of the module
    AccessDb.cs                   its schema and its sets of db
    PersonIdentity.cs             an entity with its EF configuration
    AdminPeopleRules.cs           rules its endpoints share
    AccessEventModel.cs           its business processes
  People/                         an area
    Commands/GrantAdmin.cs        an endpoint that changes something
    Queries/ListPeople.cs         an endpoint that reads ([WolverineGet])
  Users/  Stats/  BusinessProcesses/   the other areas, with the same folders
api/BccCode.Template.Domain.Core/Notes/
  Commands/  Queries/  Models/    a module without areas has the folders directly in it
  Handlers/NoteArchivedHandler.cs a [WolverineHandler]: the other way into the module
```

- **One file per endpoint.** `CreateNote.cs` holds `CreateNoteEndpoint` with its own request and response records. It is in
  `Commands/` when it changes something and in `Queries/` when it reads.
- **A message handler is a file in `Handlers/`**, marked `[WolverineHandler]`.
- **Everything else is in `Models/`**, which may have folders of its own: entities with their EF configuration, the module's
  `<Module>Db`, its messages, rules the endpoints share, its log class and its `<Module>EventModel`.
- **`README.md`** says what the module is for: a `# <Module>` heading and a first paragraph in the business's words, then a
  section per area.
- **Tests mirror the modules and their areas**, without the `Commands/` and `Queries/` folders:
  `api/tests/BccCode.Template.IntegrationTests/Access/People/AdminPeopleApiTests.cs`. The examples of a business process are a
  class of their own ([PROCESSES.md](PROCESSES.md)).
- **The frontend has `src/modules/<module>/`**, named with the backend module's name in camelCase, and the module's areas below it
  (`access/people/`). A component goes in the module, and the area, whose API it calls. A backend folder needs no folder there
  until it has a page. Shared code stays in `components/`, `lib/` and `layout/`.

### The tables

`TemplateDb` is in the shared project and knows no module: it builds its model from the entity configurations of the domain
projects. A module names its schema and reaches its tables in its `Models/<Module>Db.cs`:

```csharp
namespace BccCode.Template.Notes;

public static class NotesDb
{
    /// <summary>The Postgres schema of the module (ADR 0033).</summary>
    public const string Schema = "notes";

    extension(TemplateDb db)
    {
        public DbSet<Note> Notes => db.Set<Note>();
    }
}
```

- An entity's configuration is beside the entity and puts its table in the module's schema: `builder.ToTable("note", NotesDb.Schema)`.
- An extension property cannot be used inside a query expression. A subquery on another set is written `db.Set<RoleGrant>()`.
- Wolverine's tables and the migration history are in the base schema, `Persistence:Schema` (`public`). A PR preview has
  `pr<N>` as its base schema and puts each module's under it, `pr<N>_notes`: the model does it at run time, and
  `ModuleSchemaMigrationsSqlGenerator` when the migrations are applied, so a migration's raw SQL must not name a module's schema.
- A change to an entity comes with a migration and a new database snapshot ([AGENTS.md](../AGENTS.md), Commands).

## Adding a module

Do these in one change. Each names what fails without it.

1. **The folder**, in `Domain.Features` or `Domain.Core`, with a `README.md`: a `# <Module>` heading and a first paragraph.
   `ModulesLayoutTests.Every_module_says_what_it_is_for` fails without it.
2. **The order.** Give the module the modules it may use in `ModulesTests` (`MAY_USE`), and add it to the modules that may use
   it (`Access` uses every module). `Every_module_says_which_modules_it_may_use` fails without it.
3. **`Models/<Module>Db.cs`** with the schema and a set per entity, and the entities with their configurations in that schema.
   `Every_table_is_in_its_modules_schema` fails for a table elsewhere.
4. **The migration** (`dotnet ef migrations add`, as under Commands in [AGENTS.md](../AGENTS.md)) and the database snapshot
   (`node tools/db-snapshot/update.mjs`); `DatabaseSnapshotTests` fails without it.
5. **The endpoints**, each with its `Permission` method or on the allowlist in `PermissionConventionTests`, in `Commands/` and
   `Queries/`. A log class goes in `TemplateLogs`.
6. **`Models/<Module>EventModel.cs`**: the module's domain and a business process for every endpoint and handler
   ([PROCESSES.md](PROCESSES.md)). `EventModelTests` fails for one that is in none.
7. **The frontend folder** `src/modules/<module>/` when the module has a page, with its route in `router.ts` and its link in
   `layout/AppTopbar.vue`. `modules.test.ts` fails for a folder without a backend module of the same name.
8. **The generated files.** `pnpm --dir frontend generate` for the OpenAPI document and the client, and the integration tests,
   which rewrite [docs/event-model.md](../docs/event-model.md) and `business-process-examples.json` and fail until they are committed.
9. **The data inventory** when the module holds personal data ([docs/data-protection/data-inventory.md](../docs/data-protection/data-inventory.md)).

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
