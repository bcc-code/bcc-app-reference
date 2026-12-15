# Event Model

The business processes: the chapters of the Event Model, with the role in BCC that owns each and its version (a hash of what it says), as `jasper describe-event-model --specs` reports them. Written by `EventModelTests` from what Wolverine derives from the endpoints and handlers, what each module's `Models/<Module>EventModel.cs` declares (the business processes it owns, and its slices), and the specifications in the integration tests (`[BobcatSpec]`); do not edit it by hand. When any of them changes, the integration tests rewrite it and fail until it is committed.

| Business process | Owner | Version |
|---|---|---|
| Archive a note | Not named yet | `a3111de7` |
| Edit a note | Not named yet | `18184ce8` |
| Make someone an administrator | Not named yet | `6d0b8464` |
| Read a note | Not named yet | `d30dfca0` |
| See the business processes | Not named yet | `ee23ac49` |
| See the people | Not named yet | `3b01a09e` |
| See the statistics | Not named yet | `a422506f` |
| See what you may do | Not named yet | `fe3053b5` |
| See your notes | Not named yet | `4903a7b7` |
| Take the administrator role from someone | Not named yet | `e73afd18` |
| Write a note | Not named yet | `cfeeaccb` |

```text
Event Model 'BccCode.Template.Api': 12 slice(s)

Access
  Make someone an administrator
    PUT /api/admin/people/{personId}/admin  [Command]  <- Human via Http "The administrator makes a person an administrator"  (derived)
      description: Gives a person the admin role (a new grant, or a revoked one restored). The role reaches the person's session at their next sign-in. A set-state operation without a client version: the administrator wants the end state "is an administrator", and the answer to a repeat, or to two administrators granting at once, is the same. The save still asserts the grant's version, so a revoke and a grant racing over the same row cannot both win (the loser is answered 409 by ConflictPolicy).
      actor: Administrator
      produces: RoleGrant
      handled by: GrantAdminEndpoint.Put
      fields of RoleGrant: PersonId: Guid, Role: String, GrantedAt: DateTimeOffset, GrantedBy: Guid?, RevokedAt: DateTimeOffset?, RevokedBy: Guid?, Version: Int32, IsActive: Boolean
  See the business processes
    GET /api/admin/business-processes  [Query]  <- Human via Http "The administrator opens the business processes"  (derived)
      description: The business processes as the Event Model has them, with their examples (ADR 0034). Under /api/admin, so the admin policy applies by convention. The app builds the model from its own code on the first request and keeps it: the code does not change while it runs. The examples are the specifications in the integration tests, which the app does not load, so EventModelTests writes them to business-process-examples.json and fails until it is committed; the build embeds the file, and they are joined onto the model as jasper describe-event-model --specs joins them.
      actor: Administrator
      reads: ListBusinessProcessesResponse
      handled by: ListBusinessProcessesEndpoint.ListBusinessProcesses
  See the people
    GET /api/admin/people  [Query]  <- Human via Http "The administrator opens the people who have signed in"  (derived)
      description: The people who have signed in, one entry per identity (a person who used both providers shows twice, because they are two people in the app, ADR 0031). IsAdmin is the stored grant only: an administrator who has the role from BCC Signon's token alone has no grant until someone gives one. Under /api/admin, so the admin policy applies by convention.
      actor: Administrator
      reads: ListPeopleResponse
      handled by: ListPeopleEndpoint.Get
  See the statistics
    GET /api/admin/stats  [Query]  <- Human via Http "The administrator opens the statistics"  (derived)
      description: Under /api/admin, so the admin policy applies by convention without an attribute.
      actor: Administrator
      reads: GetStatsResponse
      handled by: GetStatsEndpoint.Get
  See what you may do
    GET /api/me  [Query]  <- Human via Http "A person opens the app"  (derived)
      actor: Anyone signed in
      reads: GetMeResponse
      handled by: GetMeEndpoint.Get
  Take the administrator role from someone
    DELETE /api/admin/people/{personId}/admin  [Command]  <- Human via Http "The administrator takes the role from a person"  (derived)
      description: Takes the admin role from a person and ends their sessions at once, so the role does not outlive the revoke. A set-state operation without a client version, like granting: with no active grant it changes nothing (204). The caller cannot revoke themselves, so the last administrator cannot lock everyone out by accident. The sessions are deleted as returned storage actions, in the transaction that saves the revoke.
      actor: Administrator
      produces: RoleGrant
      handled by: RevokeAdminEndpoint.Delete
      spec: Take the administrator role from someone/The role is taken and the persons sessions end but the administrators do not
      spec: Take the administrator role from someone/An administrator who takes the role from themselves is refused
      rule: An administrator cannot take the role from themselves
        example: Take the administrator role from someone/An administrator who takes the role from themselves is refused
      rule: The person's sessions end with the role
        example: Take the administrator role from someone/The role is taken and the persons sessions end but the administrators do not
      fields of RoleGrant: PersonId: Guid, Role: String, GrantedAt: DateTimeOffset, GrantedBy: Guid?, RevokedAt: DateTimeOffset?, RevokedBy: Guid?, Version: Int32, IsActive: Boolean

Notes
  Archive a note
    NoteArchivedMessage  <- MessageHandler "The system records that the note was archived"  (derived)
      description: Handles the message when Pub/Sub pushes it back. Delivery is at least once, so a handler must be idempotent (rule 8): this one only logs. It logs the note id, which is not personal data, and never the owner.
      command: NoteArchivedMessage
      handled by: NoteArchivedHandler.Handle
      fields of NoteArchivedMessage: NoteId: Guid
    ArchiveNoteRequest  [Command]  <- Human via Http "The owner archives a note"  (derived)
      description: Archives a note. The same 403, 404 and 409 rules as an edit; an archived note does not exist for anyone, so archiving twice is a 404.
      actor: The note's owner
      command: ArchiveNoteRequest
      publishes: NoteArchivedMessage
      handled by: ArchiveNoteEndpoint.Post
      fields of ArchiveNoteRequest: Version: Int32
  Edit a note
    EditNoteRequest  [Command]  <- Human via Http "The owner changes the title or the text"  (derived)
      description: Replaces title and body. Order of the checks: a note that does not exist is 404 and someone else's is 403 whatever the body holds, then a stale version is 409, then the body is validated. The update asserts the version again at commit, so two edits racing past Before cannot both win (the loser gets a DbUpdateConcurrencyException, answered as 409 by ConflictPolicy).
      actor: The note's owner
      command: EditNoteRequest
      handled by: EditNoteEndpoint.Post
      spec: Edit a note/The owner changes a note and its version moves on
      spec: Edit a note/An edit of a version someone has changed since changes nothing
      rule: An edit of an older version than the stored one changes nothing
        example: Edit a note/An edit of a version someone has changed since changes nothing
      examples with no rule: Edit a note/The owner changes a note and its version moves on
      fields of EditNoteRequest: Title: String, Body: String, Version: Int32
  Read a note
    GET /api/notes/{noteId}  [Query]  <- Human via Http "The owner opens a note"  (derived)
      description: One note of the caller. No owner and no other internal field in the answer: the contract is not the stored row.
      actor: The note's owner
      reads: GetNoteResponse
      handled by: GetNoteEndpoint.Get
  See your notes
    GET /api/notes  [Query]  <- Human via Http "A person opens their notes"  (derived)
      description: The caller's own, non-archived notes (the query filter hides archived ones), newest first.
      actor: Anyone signed in
      reads: ListNotesResponse
      handled by: ListNotesEndpoint.Get
  Write a note
    CreateNoteRequest  [Command]  <- Human via Http "A person writes a note"  (derived)
      description: Adds a note for the caller. Anyone signed in may; Validate parses the title and body, so Post only sees valid values.
      actor: Anyone signed in
      command: CreateNoteRequest
      produces: Note
      handled by: CreateNoteEndpoint.Post
      fields of CreateNoteRequest: Title: String, Body: String
      fields of Note: Id: Guid (identity), OwnerId: Guid, Title: String, Body: String, CreatedAt: DateTimeOffset, UpdatedAt: DateTimeOffset, ArchivedAt: DateTimeOffset?, Version: Int32

Chapter | Slices | Implemented | Specified | Hotspots
Make someone an administrator | 1 | 1 | 0 | 0
See the business processes | 1 | 1 | 0 | 0
See the people | 1 | 1 | 0 | 0
See the statistics | 1 | 1 | 0 | 0
See what you may do | 1 | 1 | 0 | 0
Take the administrator role from someone | 1 | 1 | 1 | 0
Archive a note | 2 | 2 | 0 | 0
Edit a note | 1 | 1 | 1 | 0
Read a note | 1 | 1 | 0 | 0
See your notes | 1 | 1 | 0 | 0
Write a note | 1 | 1 | 0 | 0
```
