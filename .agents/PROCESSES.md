# Business processes

- Drafted with AI assistance; a person must review it against the code before it is relied on.

How a business process is written, found, owned and changed in this repository. Read it before reading, adding or changing one.
The other conventions are in [AGENTS.md](../AGENTS.md), and what a module is and how it is laid out in [MODULES.md](MODULES.md).
Decided in [ADR 0034](../docs/adrs/0034-business-processes-as-chapters-of-the-event-model.md), as in BCC Event Planner.

## What a business process is

A business process is what the business does from start to end, such as *Edit a note*: the steps people and the system take, in
which module, by which role, the rules each step keeps, and an example of each rule. It is written in the code, as Wolverine's
Event Model, so what the `/processes` page shows is what runs: every step is an endpoint or a message handler, and every rule is
kept by a test.

Every endpoint and handler is a step of a business process, even when it is the only step: *See your notes* is one endpoint, and a
business process of its own. So the page lists everything the system does, and a new endpoint is never added without its
business process.

A business process is not a permission. Who may take a step is decided by its endpoint (its route's policy and its `Permission`
method), never by the business process.

The words, and where each is in the code:

| Here | Event Model | Code |
|---|---|---|
| Business process | chapter | a `BusinessProcess` field, and `InChapter(...)` |
| Step | slice | an endpoint's request type, its route when it has none, or a handler's message type |
| Module | domain | `builder.Domain("Notes").IncludesNamespaceOf<...>()` |
| Role that takes a step | actor | `.Actor("Administrator")`; a step without one is the system's |
| Owner | (none) | `BusinessProcess.Owner` |
| Rule | rule | `.Rule("...")` |
| Example | specification | an integration test marked `[BobcatSpec(typeof(...), Rule = "...")]` |

## Finding them

- **In the app:** `/processes` lists them with their owner and version; `/processes/<id>` shows one as a diagram by module and as
  its steps, with the role, rules, examples and code of each. It is for administrators (`GET /api/admin/business-processes`).
- **In the repository:** [docs/event-model.md](../docs/event-model.md) has the business processes with their owner and version,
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

## Adding an endpoint

A new endpoint or handler goes in a business process in the same change: as a step of the business process it belongs to, or as
a business process of its own with that one step, named after what the person does, in its module's `Models/<Module>EventModel.cs`:

```csharp
public static readonly BusinessProcess WriteANote = new("Write a note", Owner: BusinessProcess.NoOwnerYet);

// in Configure, one chain per step:
builder.Command<CreateNoteRequest>()
    .InChapter(WriteANote.Name)
    .Actor("Anyone signed in")
    .TriggeredBy("A person writes a note", TriggerKind.Human);
```

A step is opened by its name as Wolverine derives it: `Command<TRequest>()` for an endpoint with a request type, its route for one
without (`Slice("GET /api/notes")`, `Slice("DELETE /api/admin/people/{personId}/admin")`), and its message type for a handler
(`Slice(nameof(NoteArchivedMessage))`). A read is a business process of its own (*See your notes*), taken by the role that reads.

## Adding a business process

1. Look for it first (Finding them), and for a business process it is a step of.
2. Build the steps. A step a person takes is an endpoint; a step the system takes is a `[WolverineHandler]`. The Event Model can
   describe a step before it is built, but a business process here may not have one: the tests fail for a step no code takes.
3. Declare it in the owning module's `Models/<Module>EventModel.cs`, which you create if the module has none:

   ```csharp
   public sealed class NotesEventModel : EventModelDefinition
   {
       public static readonly BusinessProcess EditANote = new("Edit a note", Owner: BusinessProcess.NoOwnerYet);

       public override void Configure(EventModelBuilder builder)
       {
           builder.Domain("Notes").IncludesNamespaceOf<Note>();

           builder.Command<EditNoteRequest>()
               .InChapter(EditANote.Name)
               .Actor("The note's owner")
               .TriggeredBy("The owner changes the title or the text", TriggerKind.Human)
               .Rule("An edit of an older version than the stored one changes nothing");
       }
   }
   ```

   - Nothing is registered by hand: the host finds every `EventModelDefinition` in the domain projects, and
     `TemplateDomains.BusinessProcesses` finds every `BusinessProcess` field on them.
   - Each step is one chain: open it, then `.InChapter(X.Name)` as its first call. Never call `builder.InChapter(...)` on its own:
     it puts every later step that names no chapter in that business process, and no test notices.
   - Declare only what Wolverine cannot derive from the code; where it derives something, the derived claim wins. It sees a
     message an endpoint or handler returns (the archive's `NoteArchivedMessage`), which links the two steps; it does not see one
     sent with `InvokeAsync`, so such a step declares `.Publishes<T>()`.
   - A step taken by a handler is named after its message:
     `builder.Slice(nameof(NoteArchivedMessage)).InChapter(...).TriggeredBy("The system records that the note was archived", TriggerKind.MessageHandler)`.
4. Give every rule an example: an integration test of the step, in a test class marked `[BobcatFeature("<name of the business
   process>")]`, marked `[BobcatSpec(typeof(<request or message>), Rule = "<the rule's text, exactly>")]` (or
   `[BobcatSpec(SliceName = "<route>", ...)]` for a step without a request type) instead of `[Fact]`, with `// Given`, `// When`
   and `// Then` comments as its steps (`Notes/EditNoteTests.cs`). A spec without `Rule` is an example of the step as a whole,
   such as the one where everything goes well. The example is named after the test method; `Name = "..."` names it when the
   method's name cannot. Bobcat ties a class to one business process, so its examples are a class of their own; helpers that
   other tests share go in an abstract base class (`NotesTest`).
5. Run the integration tests. `EventModelTests` rewrites [docs/event-model.md](../docs/event-model.md) and
   `api/BccCode.Template.Domain.Features/Access/BusinessProcesses/business-process-examples.json` and fails until both are
   committed; run them again after committing. Never edit either by hand. If a step is a new endpoint, `pnpm --dir frontend
   generate` updates the OpenAPI document and the client.

The page needs no change: it builds every business process from the app's own code on the first request and joins the examples on
from the file.

## The rules

`EventModelTests` (`api/tests/BccCode.Template.IntegrationTests/Access/BusinessProcesses/`) fails when one is broken:

- A business process is declared once, as a `BusinessProcess` field, and its name is unique.
- Every endpoint and handler is a step of a business process.
- Every chapter is a declared business process, and every declared business process has at least one step.
- Every step is built: an endpoint or a handler takes it.
- Every step is in a module's domain.
- Nothing is left open: every rule has an example, every example names a rule the step has (or none), and the code contradicts no
  declaration.
- Every example has its `// Given`, `// When` and `// Then` comments.
- The generated files are committed, and the page serves the same business processes as the tests build.

How to write one:

- **Name:** what the business does, as a verb with its object: *Edit a note*. It is the page's heading and its address
  (`edit-a-note`), so renaming it changes the address.
- **Trigger:** what starts the step, as a sentence about the person or the system: *The owner changes the title or the text*.
- **Rule:** one sentence of what may or may not be, as the owner would say it, not how the code checks it.
- **Example:** Given, When and Then in the business's words, and a test that asserts what its Then says.
- **Language:** English, like the rest of the repository. The page shows business processes as the code has them and does not
  translate them.

## Versions

A business process's version is the first eight characters of a SHA-256 hash of what it says: its name, owner, steps (with their
module, trigger, role, screen, messages, rules and examples, but not where their code is, so moving a file changes no version) and
the links between them. It changes exactly when one of these changes, so an approval can name the version it approved. Never set
it by hand. The approval itself is not built yet ([ADR 0034](../docs/adrs/0034-business-processes-as-chapters-of-the-event-model.md)).

## Changing or removing one

- **A rule:** change its text in `.Rule(...)` and in the `Rule = "..."` of its examples together, and the examples themselves when
  the rule means something else.
- **A step:** change the code and the declaration together. A step in a new module joins as described under Ownership.
- **The owner:** only when the business says so, in place of `BusinessProcess.NoOwnerYet`.
- **The name:** change it in the `BusinessProcess` field and in `[BobcatFeature(...)]`. The page's address changes with it.
- **Removing one:** remove its field and every `InChapter` that refers to it, and turn its specs back into `[Fact]` tests, or
  remove them with the behaviour they show.

In every case, run the integration tests and commit the files they rewrite.
