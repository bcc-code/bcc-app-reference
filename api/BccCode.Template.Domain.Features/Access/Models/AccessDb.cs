using BccCode.Template.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BccCode.Template.Access;

/// <summary>The module's tables in <see cref="TemplateDb"/>, which knows no module (ADR 0033).</summary>
public static class AccessDb
{
    /// <summary>The Postgres schema of the module (ADR 0033).</summary>
    public const string Schema = "access";

    extension(TemplateDb db)
    {
        /// <summary>Who has signed in with which provider (ADR 0031). The host's sign-in records them.</summary>
        public DbSet<PersonIdentity> PersonIdentities => db.Set<PersonIdentity>();

        /// <summary>The roles stored for people (ADR 0031).</summary>
        public DbSet<RoleGrant> RoleGrants => db.Set<RoleGrant>();
    }
}
