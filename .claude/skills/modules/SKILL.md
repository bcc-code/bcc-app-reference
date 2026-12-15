---
name: modules
description: "Where code goes in this app's modular monolith and the rules between its modules (ADR 0033): the Shared, Domain.Core and Domain.Features projects, a module's Commands/, Queries/, Handlers/ and Models/ folders and its one namespace, its Postgres schema, which module may use which (MAY_USE in ModulesTests), who writes a table, and messages between modules. Use whenever the task adds or moves an endpoint, handler, entity, message, test or frontend page, adds an area or a module, touches TemplateDb, a <Module>Db or a table's schema, or asks where a file goes, even when it does not say 'module'."
---

# Modules

- Drafted with AI assistance; a person must review it against the code before it is relied on.

What a module is, where a file goes, and the rules between modules. The rest of the conventions are in
[AGENTS.md](../../../AGENTS.md); business processes are in the `business-processes` skill. Decided in
[ADR 0033](../../../docs/adrs/0033-modules-in-domain-projects-with-a-schema-each.md), as in bcc-core and BCC Event Planner.

Read a reference only when the task needs it:

- [references/adding-a-module.md](references/adding-a-module.md): whether a change is a new endpoint, a new area or a new module,
  which project a module goes in, and the steps to add one, with what fails without each.
- [references/tables-and-schemas.md](references/tables-and-schemas.md): a module's `<Module>Db`, its Postgres schema, the schemas
  of a PR preview, and raw SQL.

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

## Where a file goes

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
  class of their own (the `business-processes` skill).
- **The frontend has `src/modules/<module>/`**, named with the backend module's name in camelCase, and the module's areas below it
  (`access/people/`). A component goes in the module, and the area, whose API it calls. A backend folder needs no folder there
  until it has a page. Shared code stays in `components/`, `lib/` and `layout/`.

A module's tables are in its own schema, named in `Models/<Module>Db.cs`, which reaches them as `db.Notes`: see
[references/tables-and-schemas.md](references/tables-and-schemas.md).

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
  `using` of the owning module, because a module's sets are extension properties (see [references/tables-and-schemas.md](references/tables-and-schemas.md)), so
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

The compiler and the architecture tests keep these rules (`ModulesTests`, `ModulesLayoutTests`, `PermissionConventionTests`,
`EventModelTests`, `frontend/src/modules.test.ts`; the table is in
[references/adding-a-module.md](references/adding-a-module.md#what-keeps-it)). Never weaken one to make a build green: fix the
cause, or stop and report.
