using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace BccCode.Template.Persistence;

/// <summary>
/// The relational store: ordinary tables, one model for the API, the seeder and the migrations. It knows no module (ADR 0033):
/// each module maps its tables in its own <c>IEntityTypeConfiguration</c>s and reaches them through extension properties in its
/// <c>Models/&lt;Module&gt;Db.cs</c> (<c>db.Notes</c>), so the context is given the domain projects to build its model from
/// (<see cref="TemplateDbDomains"/>). Endpoints use it directly: no repository on top of it (standard 12).
/// </summary>
/// <param name="options">The settings from <see cref="Configure"/> and the provider.</param>
/// <param name="schema">
/// The base schema (<see cref="PersistenceSchema"/>): <c>public</c>, or a PR preview's <c>pr&lt;N&gt;</c>, which the module schemas
/// are put under (<c>pr12_notes</c>). Null for the design-time model that migrations are written from, which keeps the modules'
/// own schemas.
/// </param>
/// <param name="domains">The domain projects whose entity configurations make up the model.</param>
public sealed class TemplateDb(DbContextOptions<TemplateDb> options, TemplateDbSchema schema, TemplateDbDomains domains) : DbContext(options)
{
    public const string MigrationsHistoryTable = "__ef_migrations_history";

    /// <summary>The base schema: <c>public</c>, a preview's <c>pr&lt;N&gt;</c>, or null at design time.</summary>
    public string? Schema { get; } = schema.Name;

    /// <summary>The base schema the model puts the module schemas under, or null for a model that keeps them as they are.</summary>
    private string? ModelSchema
    {
        get { return schema.ForMigrations ? null : schema.Name; }
    }

    // The host's sign-in sessions and the Data Protection key ring: this project's own tables, which belong to no module.
    public DbSet<AuthSessionRow> AuthSessions => Set<AuthSessionRow>();

    public DbSet<DataProtectionKeyRow> DataProtectionKeys => Set<DataProtectionKeyRow>();

    /// <summary>
    /// Deletes every row of every table in the model without firing triggers, except the tables of the entity
    /// types in <paramref name="keep"/>. Only the seeder's reset and the integration tests call it; they run only against
    /// disposable databases.
    /// </summary>
    public async Task DeleteAllDataAsync(IReadOnlyCollection<Type>? keep = null, CancellationToken cancellationToken = default)
    {
        var tables = Model.GetEntityTypes().Where(e => keep?.Contains(e.ClrType) != true)
            .Select(e => $"{Quote(e.GetSchema()!)}.{Quote(e.GetTableName()!)}").Distinct();
#pragma warning disable EF1002 // Table names from the model, quoted.
        await Database.ExecuteSqlRawAsync($"truncate {string.Join(", ", tables)}", cancellationToken);
#pragma warning restore EF1002
    }

    private static string Quote(string identifier)
    {
        return new NpgsqlCommandBuilder().QuoteIdentifier(identifier);
    }

    /// <summary>The settings every <see cref="TemplateDb"/> shares: the app's, the migrations' and the design-time factory's.</summary>
    public static DbContextOptionsBuilder Configure(DbContextOptionsBuilder builder)
    {
        return builder
            .UseSnakeCaseNamingConvention()
            // One model per base schema: a preview's module schemas are under its own.
            .ReplaceService<IModelCacheKeyFactory, SchemaModelCacheKeyFactory>()
            // The same for the migrations: they name the modules' own schemas.
            .ReplaceService<IMigrationsSqlGenerator, ModuleSchemaMigrationsSqlGenerator>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // This project's own tables, then each module's, each in the schema its configuration names (ADR 0033).
        foreach (var assembly in domains.Assemblies.Prepend(typeof(TemplateDb).Assembly).Distinct())
            modelBuilder.ApplyConfigurationsFromAssembly(assembly);

        if (ModelSchema is null) return;
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
            entity.SetSchema(PersistenceSchema.Of(ModelSchema, entity.GetSchema()
                ?? throw new InvalidOperationException($"{entity.ClrType.Name} names no schema: its configuration calls ToTable(name, <Module>Db.Schema).")));
    }

    private sealed class SchemaModelCacheKeyFactory : IModelCacheKeyFactory
    {
        public object Create(DbContext context, bool designTime)
        {
            return (context.GetType(), (context as TemplateDb)?.ModelSchema, designTime);
        }
    }
}

/// <summary>The base schema a <see cref="TemplateDb"/> puts the module schemas under; <see cref="ForDesignTime"/> leaves them as they are.</summary>
/// <param name="Name">The base schema (<see cref="PersistenceSchema"/>).</param>
/// <param name="ForMigrations">
/// For the context that applies the migrations: its model keeps the module schemas as the migrations and their snapshot name
/// them, or EF refuses to migrate, and <see cref="ModuleSchemaMigrationsSqlGenerator"/> puts them under <paramref name="Name"/>.
/// </param>
public sealed record TemplateDbSchema(string? Name, bool ForMigrations = false)
{
    public static readonly TemplateDbSchema ForDesignTime = new((string?)null);
}

/// <summary>The domain projects whose entity configurations make up the model: <c>TemplateDomains.Assemblies</c>, registered once per host.</summary>
public sealed record TemplateDbDomains(IReadOnlyList<Assembly> Assemblies);
