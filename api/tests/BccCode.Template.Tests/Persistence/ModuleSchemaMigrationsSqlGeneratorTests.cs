using BccCode.Template.Persistence;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace BccCode.Template.Tests.Persistence;

/// <summary>A preview's migrations put each module's schema under the base schema, in every operation and in the operations inside one.</summary>
public sealed class ModuleSchemaMigrationsSqlGeneratorTests
{
    [Fact]
    public void A_module_schema_goes_under_the_preview_schema_and_the_base_schema_stays()
    {
        var ensure = new EnsureSchemaOperation { Name = "notes" };
        var ensureBase = new EnsureSchemaOperation { Name = "pr12" };
        var move = new RenameTableOperation { Name = "note", NewName = "note", NewSchema = "notes" };
        var unqualified = new DropTableOperation { Name = "old" };
        var create = new CreateTableOperation
        {
            Name = "role_grants",
            Schema = "access",
            Columns = { new AddColumnOperation { Name = "person_id", Table = "role_grants", Schema = "access", ClrType = typeof(Guid) } },
            ForeignKeys = { new AddForeignKeyOperation { Name = "fk", Table = "role_grants", Schema = "access", PrincipalTable = "note", PrincipalSchema = "notes" } },
        };

        foreach (var operation in new MigrationOperation[] { ensure, ensureBase, move, unqualified, create })
        {
            ModuleSchemaMigrationsSqlGenerator.PutUnder("pr12", operation);
            ModuleSchemaMigrationsSqlGenerator.PutUnder("pr12", operation);   // twice, as a cached migration would be
        }

        ensure.Name.Should().Be("pr12_notes");
        ensureBase.Name.Should().Be("pr12", "the base schema holds the migration history");
        move.NewSchema.Should().Be("pr12_notes");
        move.Schema.Should().BeNull("search_path finds a table the first migrations made in the base schema");
        unqualified.Schema.Should().BeNull();
        create.Schema.Should().Be("pr12_access");
        create.Columns.Single().Schema.Should().Be("pr12_access");
        create.ForeignKeys.Single().PrincipalSchema.Should().Be("pr12_notes");
    }

    [Theory]
    [InlineData(null, "notes")]
    [InlineData("public", "notes")]
    [InlineData("pr7", "pr7_notes")]
    public void A_table_of_a_module_is_in_its_schema_or_under_the_preview_schema(string? baseSchema, string expected)
    {
        PersistenceSchema.Of(baseSchema, "notes").Should().Be(expected);
    }
}
