using System.Collections;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Query;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.Internal;
using Npgsql.EntityFrameworkCore.PostgreSQL.Migrations;

namespace BccCode.Template.Persistence;

/// <summary>
/// Applies a migration to a PR preview's schemas (ADR 0033): a migration names a module's own schema (<c>notes</c>), and for the
/// base schema <c>pr12</c> the SQL names <c>pr12_notes</c> (<see cref="PersistenceSchema.Of"/>), as the app's model does. For
/// <c>public</c> it changes nothing. The base schema itself (the migration history) and an operation without a schema, which
/// <c>search_path</c> resolves to the base schema, are left as they are. A raw SQL operation is not read, so it must not name a
/// module's schema.
/// </summary>
#pragma warning disable EF1001 // Npgsql's generator takes its singleton options, an internal type, in its constructor.
public sealed class ModuleSchemaMigrationsSqlGenerator(
    MigrationsSqlGeneratorDependencies dependencies, INpgsqlSingletonOptions npgsqlSingletonOptions, IQuerySqlGeneratorFactory querySqlGeneratorFactory)
    : NpgsqlMigrationsSqlGenerator(dependencies, npgsqlSingletonOptions, querySqlGeneratorFactory)
#pragma warning restore EF1001
{
    // The names an operation gives a schema in: a table's and a foreign key's principal's, a renamed table's new one, and the
    // name of a schema operation (EnsureSchema).
    private static readonly string[] SCHEMA_PROPERTIES = ["Schema", "NewSchema", "PrincipalSchema"];

    public override IReadOnlyList<MigrationCommand> Generate(
        IReadOnlyList<MigrationOperation> operations, IModel? model = null, MigrationsSqlGenerationOptions options = MigrationsSqlGenerationOptions.Default)
    {
        if (Dependencies.CurrentContext.Context is TemplateDb { Schema: { } baseSchema } && baseSchema != PersistenceSchema.Default)
            foreach (var operation in operations) PutUnder(baseSchema, operation);
        return base.Generate(operations, model, options);
    }

    /// <summary>Puts every schema <paramref name="operation"/> names, and those of the operations in it (a new table's columns and keys), under the base schema.</summary>
    internal static void PutUnder(string baseSchema, MigrationOperation operation)
    {
        foreach (var property in operation.GetType().GetProperties().Where(p => p.GetIndexParameters().Length == 0))
        {
            var isSchema = property.PropertyType == typeof(string) && property.CanWrite
                && (SCHEMA_PROPERTIES.Contains(property.Name) || (property.Name == "Name" && operation is EnsureSchemaOperation or DropSchemaOperation));
            if (isSchema && property.GetValue(operation) is string schema && schema != baseSchema && !schema.StartsWith($"{baseSchema}_", StringComparison.Ordinal))
                property.SetValue(operation, PersistenceSchema.Of(baseSchema, schema));
            else if (property.GetValue(operation) is MigrationOperation inner)
                PutUnder(baseSchema, inner);
            else if (property.PropertyType != typeof(string) && property.GetValue(operation) is IEnumerable items)
                foreach (var item in items.OfType<MigrationOperation>()) PutUnder(baseSchema, item);
        }
    }
}
