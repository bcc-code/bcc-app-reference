using BccCode.Template.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BccCode.Template.Api.Configuration;

/// <summary>
/// The model <c>dotnet ef migrations add</c> and <c>has-pending-model-changes</c> compare against: no schema, as the
/// migrations are applied in transactions that <c>set local search_path</c>. It never connects.
/// </summary>
public sealed class DesignTimeTemplateDbFactory : IDesignTimeDbContextFactory<TemplateDb>
{
    public TemplateDb CreateDbContext(string[] args)
    {
        var options = TemplateDb.Configure(new DbContextOptionsBuilder<TemplateDb>())
            .UseNpgsql("Host=localhost;Database=design-time", npgsql => npgsql.MigrationsHistoryTable(TemplateDb.MigrationsHistoryTable))
            .Options;
        return new TemplateDb((DbContextOptions<TemplateDb>)options, TemplateDbSchema.ForMigrations, new TemplateDbDomains(TemplateDomains.Assemblies));
    }
}
