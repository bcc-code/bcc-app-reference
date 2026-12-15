using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BccCode.Template.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261215124631_MoveTablesToModuleSchemas : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "security");

        migrationBuilder.EnsureSchema(
            name: "notes");

        migrationBuilder.EnsureSchema(
            name: "access");

        migrationBuilder.RenameTable(
            name: "role_grants",
            newName: "role_grants",
            newSchema: "access");

        migrationBuilder.RenameTable(
            name: "person_identities",
            newName: "person_identities",
            newSchema: "access");

        migrationBuilder.RenameTable(
            name: "note",
            newName: "note",
            newSchema: "notes");

        migrationBuilder.RenameTable(
            name: "data_protection_keys",
            newName: "data_protection_keys",
            newSchema: "security");

        migrationBuilder.RenameTable(
            name: "auth_sessions",
            newName: "auth_sessions",
            newSchema: "security");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.RenameTable(
            name: "role_grants",
            schema: "access",
            newName: "role_grants");

        migrationBuilder.RenameTable(
            name: "person_identities",
            schema: "access",
            newName: "person_identities");

        migrationBuilder.RenameTable(
            name: "note",
            schema: "notes",
            newName: "note");

        migrationBuilder.RenameTable(
            name: "data_protection_keys",
            schema: "security",
            newName: "data_protection_keys");

        migrationBuilder.RenameTable(
            name: "auth_sessions",
            schema: "security",
            newName: "auth_sessions");
    }
}
