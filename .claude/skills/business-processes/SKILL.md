---
name: business-processes
description: "Business processes in this app are chapters of Wolverine's Event Model (ADR 0034): every endpoint and message handler is a step of one, declared in its module's Models/<Module>EventModel.cs, and every rule has a [BobcatSpec] integration test as its example; EventModelTests writes docs/event-model.md and business-process-examples.json. Use whenever the task adds, renames or removes an endpoint or a handler, adds or changes a rule, an owner or an example, touches a *EventModel.cs, a [BobcatSpec] or [BobcatFeature] test, docs/event-model.md or the /processes page, or when EventModelTests fails."
---

# Business processes

- Drafted with AI assistance; a person must review it against the code before it is relied on.

How a business process is declared, and what every new endpoint or handler needs. The other conventions are in
[AGENTS.md](../../../AGENTS.md); where a file goes is in the `modules` skill. Decided in
[ADR 0034](../../../docs/adrs/0034-business-processes-as-chapters-of-the-event-model.md), as in BCC Event Planner.

Two packages from [bcc-platform-sdks](https://github.com/bcc-code/bcc-platform-sdks/tree/main/libraries/BccCode.BusinessProcesses) hold what is not this app's, so every BCC app declares its business processes
the same way: `BccCode.BusinessProcesses` has `BusinessProcess` and `BusinessProcessCatalog`, which builds what the page shows, and
`BccCode.BusinessProcesses.Testing` has `BusinessProcessChecks`, the rules below and the files they write. A change to them is made
there and comes here as a new version in `Directory.Packages.props`. The app has the rest: the host registers the domain projects
once (`AddBusinessProcesses`), Access has the page's endpoint (one call to the catalog) and the examples file, `EventModelTests`
runs the checks, and each module has its own business processes.

Read a reference only when the task needs it:

- [references/adding-a-business-process.md](references/adding-a-business-process.md): a business process with steps of its own,
  in more than one module, with rules and their examples, and how to word one.
- [references/finding-owning-and-versions.md](references/finding-owning-and-versions.md): finding them (`grep`, `jasper
  describe-event-model`), who owns one, versions, and changing or removing one.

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

## Adding an endpoint or a handler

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

Give each rule of the step an example, as [references/adding-a-business-process.md](references/adding-a-business-process.md)
says (step 4), then run the integration tests: `EventModelTests` rewrites `docs/event-model.md` and the examples file, and fails
until both are committed.

## What EventModelTests checks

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
