using BccCode.Template.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BccCode.Template.Notes;

/// <summary>The module's tables in <see cref="TemplateDb"/>, which knows no module (ADR 0033).</summary>
public static class NotesDb
{
    /// <summary>The Postgres schema of the module (ADR 0033).</summary>
    public const string Schema = "notes";

    extension(TemplateDb db)
    {
        public DbSet<Note> Notes => db.Set<Note>();
    }
}
