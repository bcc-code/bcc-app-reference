# Notes

A person's own notes: they write, read, edit and archive them, and nobody else sees them. It is the template's sample module:
an app made from the template replaces it with its own modules, and keeps the way it is built (ownership checked in
`Permission`, a `version` the client sends back, soft removal by archiving, a message after the commit).

- **Endpoints:** `Commands/` creates, edits and archives a note; `Queries/` lists the caller's notes and reads one.
- **Handlers:** `NoteArchivedHandler` reacts to `NoteArchivedMessage`, which the archive returns: the sample internal message.
- **Tables:** `note`, in the schema `notes` (`Models/NotesDb.cs`).
