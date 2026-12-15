using BccCode.Template.EventModeling;
using JasperFx.Events.EventModeling;

namespace BccCode.Template.Notes;

/// <summary>
/// The business processes this module owns, and what the code cannot say about its slices in the Event Model
/// (docs/event-model.md, ADR 0034): the chapter each is a step of, the role that takes it and the rules it keeps. Wolverine
/// derives the rest from the endpoints and handlers, and a derived claim beats one declared here. Each rule needs a
/// specification that claims it, or <c>EventModelTests</c> fails.
/// </summary>
public sealed class NotesEventModel : EventModelDefinition
{
    public static readonly BusinessProcess WriteANote = new("Write a note", Owner: BusinessProcess.NoOwnerYet);
    public static readonly BusinessProcess SeeYourNotes = new("See your notes", Owner: BusinessProcess.NoOwnerYet);
    public static readonly BusinessProcess ReadANote = new("Read a note", Owner: BusinessProcess.NoOwnerYet);
    public static readonly BusinessProcess EditANote = new("Edit a note", Owner: BusinessProcess.NoOwnerYet);
    public static readonly BusinessProcess ArchiveANote = new("Archive a note", Owner: BusinessProcess.NoOwnerYet);

    public override void Configure(EventModelBuilder builder)
    {
        // Every endpoint and handler of this module is in its domain: the Event Model's word for a module.
        builder.Domain("Notes").IncludesNamespaceOf<Note>();

        builder.Command<CreateNoteRequest>()
            .InChapter(WriteANote.Name)
            .Actor("Anyone signed in")
            .TriggeredBy("A person writes a note", TriggerKind.Human);

        builder.Slice("GET /api/notes")
            .InChapter(SeeYourNotes.Name)
            .Actor("Anyone signed in")
            .TriggeredBy("A person opens their notes", TriggerKind.Human);

        builder.Slice("GET /api/notes/{noteId}")
            .InChapter(ReadANote.Name)
            .Actor("The note's owner")
            .TriggeredBy("The owner opens a note", TriggerKind.Human);

        builder.Command<EditNoteRequest>()
            .InChapter(EditANote.Name)
            .Actor("The note's owner")
            .TriggeredBy("The owner changes the title or the text", TriggerKind.Human)
            .Rule("An edit of an older version than the stored one changes nothing");

        builder.Command<ArchiveNoteRequest>()
            .InChapter(ArchiveANote.Name)
            .Actor("The note's owner")
            .TriggeredBy("The owner archives a note", TriggerKind.Human);

        builder.Slice(nameof(NoteArchivedMessage))
            .InChapter(ArchiveANote.Name)
            .TriggeredBy("The system records that the note was archived", TriggerKind.MessageHandler);
    }
}
