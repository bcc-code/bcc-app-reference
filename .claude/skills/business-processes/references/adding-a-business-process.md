# Adding a business process

Part of the `business-processes` skill ([SKILL.md](../SKILL.md)). Drafted with AI assistance; a person must review it against the code before it is relied on.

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

   - Nothing is registered by hand: `AddBusinessProcesses(TemplateDomains.Assemblies)` in the host finds every
     `EventModelDefinition` in the domain projects and every `BusinessProcess` field on them.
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
5. Run the integration tests. `EventModelTests` rewrites [docs/event-model.md](../../../../docs/event-model.md) and
   `api/BccCode.Template.Domain.Features/Access/BusinessProcesses/business-process-examples.json` and fails until both are
   committed; run them again after committing. Never edit either by hand. If a step is a new endpoint, `pnpm --dir frontend
   generate` updates the OpenAPI document and the client.

The page needs no change: it builds every business process from the app's own code on the first request and joins the examples on
from the file.

## How to write one

- **Name:** what the business does, as a verb with its object: *Edit a note*. It is the page's heading and its address
  (`edit-a-note`), so renaming it changes the address.
- **Trigger:** what starts the step, as a sentence about the person or the system: *The owner changes the title or the text*.
- **Rule:** one sentence of what may or may not be, as the owner would say it, not how the code checks it.
- **Example:** Given, When and Then in the business's words, and a test that asserts what its Then says.
- **Language:** English, like the rest of the repository. The page shows business processes as the code has them and does not
  translate them.
