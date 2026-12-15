using Wolverine.Attributes;

namespace BccCode.Template.Notes;

/// <summary>
/// Handles the message when Pub/Sub pushes it back. Delivery is at least once, so a handler must be idempotent (rule 8): this one only
/// logs. It logs the note id, which is not personal data, and never the owner.
/// </summary>
[WolverineHandler]
public static class NoteArchivedHandler
{
    public static void Handle(NoteArchivedMessage message, NotesLog log)
    {
        log.Archived(message.NoteId);
    }
}
