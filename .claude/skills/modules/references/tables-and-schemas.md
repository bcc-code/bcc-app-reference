# Tables and schemas

Part of the `modules` skill ([SKILL.md](../SKILL.md)). Drafted with AI assistance; a person must review it against the code before it is relied on.

`TemplateDb` is in the shared project and knows no module: it builds its model from the entity configurations of the domain
projects. A module names its schema and reaches its tables in its `Models/<Module>Db.cs`:

```csharp
namespace BccCode.Template.Notes;

public static class NotesDb
{
    /// <summary>The Postgres schema of the module (ADR 0033).</summary>
    public const string Schema = "notes";

    extension(TemplateDb db)
    {
        public DbSet<Note> Notes => db.Set<Note>();
    }
}
```

- An entity's configuration is beside the entity and puts its table in the module's schema: `builder.ToTable("note", NotesDb.Schema)`.
- An extension property cannot be used inside a query expression. A subquery on another set is written `db.Set<RoleGrant>()`.
- Wolverine's tables and the migration history are in the base schema, `Persistence:Schema` (`public`). A PR preview has
  `pr<N>` as its base schema and puts each module's under it, `pr<N>_notes`: the model does it at run time, and
  `ModuleSchemaMigrationsSqlGenerator` when the migrations are applied, so a migration's raw SQL must not name a module's schema.
- A change to an entity comes with a migration and a new database snapshot ([AGENTS.md](../../../../AGENTS.md), Commands).
