using BccCode.Template.Messaging;

namespace BccCode.Template.Notes;

/// <summary>
/// The sample internal message: it leaves the archive slice through the outbox, goes out on the Pub/Sub topic and comes back as a
/// push to <c>/internal/pubsub/messages</c>. A thin notification that names the note and nothing else (standard 13, rule 1). An app
/// that has no use for it deletes this file and the line in <c>ArchiveNote</c>, and its handler; the pipeline stays.
/// </summary>
public sealed record NoteArchivedMessage(Guid NoteId) : IInternalMessage;
