# Finding, owning and versioning business processes

Part of the `business-processes` skill ([SKILL.md](../SKILL.md)). Drafted with AI assistance; a person must review it against the code before it is relied on.

## Finding them

- **In the app:** `/processes` lists them with their owner and version; `/processes/<id>` shows one as a diagram by module and as
  its steps, with the role, rules, examples and code of each. It is for administrators (`GET /api/admin/business-processes`).
- **In the repository:** [docs/event-model.md](../../../../docs/event-model.md) has the business processes with their owner and version,
  and their steps by module.
- **In the code:**

  ```bash
  grep -rn "new BusinessProcess(" api/BccCode.Template.Domain.*   # where each is declared, with its owner
  grep -rn "InChapter(" api/BccCode.Template.Domain.*             # every module with a step in one
  grep -rn "BobcatFeature(" api/tests                             # the tests with the examples
  ```

- **From Wolverine itself**, after `dotnet build BccCode.Template.slnx` (the connection string is not opened, it only needs a
  value; `--specs` needs an absolute path; add `--mermaid` for a diagram, or leave out `--chapter` for all):

  ```bash
  ASPNETCORE_ENVIRONMENT=Development ConnectionStrings__template="Host=localhost" dotnet run --project api/BccCode.Template.Api -- jasper describe-event-model --chapter "Edit a note" --specs "$PWD/api/tests/BccCode.Template.IntegrationTests/bin/Debug/net11.0/BccCode.Template.IntegrationTests.dll"
  ```

## Ownership

- **Owner:** the role in BCC that answers for the business process: it decides how it should go and approves a change to it
  (Producer, COO). It is a role in the organization, not in the app, and gives no access. Only the business names it. Until it
  has, the owner is `BusinessProcess.NoOwnerYet` ("Not named yet"), which is how the placeholders are found; say so in the pull
  request. In the template every owner is a placeholder.
- **Owning module:** the module the business process is declared in: the module of the step that starts it. *Archive a note*
  starts at the owner's `ArchiveNote` endpoint, so Notes owns it (`NotesEventModel.ArchiveANote`), and its handler step is in Notes too.
- **Steps in other modules:** a module refers only to the modules below it (`ModulesTests`), so
  - a module above the owner joins the chapter by referring to the owner's field, `NotesEventModel.ArchiveANote.Name`, never by
    writing the name again;
  - the owner declares the steps of the modules below it in its own file, as they cannot see its field;
  - either way, the module whose code takes a step declares its own domain, in its own `Models/<Module>EventModel.cs`.
- **Role of a step (actor):** who takes it, as the business says it. Use the app's role when there is one (`Administrator`),
  `Anyone signed in` for a step every signed-in person may take, or the role the data gives (`The note's owner`). A step with no
  actor is taken by the system, such as a handler.

## Versions

A business process's version is the first eight characters of a SHA-256 hash of what it says: its name, owner, steps (with their
module, trigger, role, screen, messages, rules and examples, but not where their code is, so moving a file changes no version) and
the links between them. It changes exactly when one of these changes, so an approval can name the version it approved. Never set
it by hand. The approval itself is not built yet ([ADR 0034](../../../../docs/adrs/0034-business-processes-as-chapters-of-the-event-model.md)).

## Changing or removing one

- **A rule:** change its text in `.Rule(...)` and in the `Rule = "..."` of its examples together, and the examples themselves when
  the rule means something else.
- **A step:** change the code and the declaration together. A step in a new module joins as described under Ownership.
- **The owner:** only when the business says so, in place of `BusinessProcess.NoOwnerYet`.
- **The name:** change it in the `BusinessProcess` field and in `[BobcatFeature(...)]`. The page's address changes with it.
- **Removing one:** remove its field and every `InChapter` that refers to it, and turn its specs back into `[Fact]` tests, or
  remove them with the behaviour they show.

In every case, run the integration tests and commit the files they rewrite.
