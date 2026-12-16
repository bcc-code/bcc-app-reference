using System.Reflection;
using BccCode.Template.Api.Configuration;
using BccCode.Template.Notes;
using BccCode.Template.Persistence;
using Microsoft.EntityFrameworkCore;
using Wolverine.Persistence;

namespace BccCode.Template.ArchitectureTests;

/// <summary>
/// The system is a modular monolith (ADR 0033): a module is a folder of a domain project with a Postgres schema of its own.
/// Inside a module, code uses what it needs. A module uses only the modules below it, and only the owner adds to, changes or
/// removes from a table. These tests read the source and the assemblies and fail for a use or a write that goes the wrong way.
/// They see what a file names: its usings, which the build keeps to what is needed (IDE0005); a module's types and its sets of
/// <c>db</c> are in its one namespace, so any use of them is a using. They see the writes an endpoint or a handler returns as
/// storage actions (<c>Storage.Insert(note)</c>, <c>UnitOfWork&lt;T&gt;</c>), not a change to a record another module's query
/// loaded. The build keeps one direction itself: a module of the core project cannot name one of the features project.
/// </summary>
public sealed class ModulesTests
{
    /// <summary>
    /// The modules each module may use. Notes is built on nothing. Access is above every other module: it answers who has
    /// signed in, holds their roles, and counts the notes for the administrators.
    /// </summary>
    private static readonly Dictionary<string, string[]> MAY_USE = new()
    {
        ["Notes"] = [],
        ["Access"] = ["Notes"],
    };

    [Fact]
    public void A_module_uses_only_the_modules_below_it()
    {
        var uses = Domains.Files()
            .SelectMany(file => file.Lines
                .Where(line => line.StartsWith("using " + Domains.Root, StringComparison.Ordinal))
                .Select(line => (Path: $"{file.Module}/{file.Path}", From: file.Module, To: Domains.ModuleOf(line["using ".Length..].TrimEnd(';'))))
                // A using of what every module shares (Persistence, Security, Messaging) has no module.
                .Where(use => use.To is not null && use.To != use.From))
            .ToList();

        uses.Should().Contain(use => use.From == "Access" && use.To == "Notes", "the sweep must find the uses");
        uses.Where(use => !MAY_USE[use.From].Contains(use.To)).Select(use => $"{use.Path} ({use.From}) uses {use.To}")
            .Should().BeEmpty("a module uses only the modules below it (ADR 0033)");
    }

    [Fact]
    public void Only_the_owner_adds_to_changes_or_removes_from_a_table()
    {
        var writes = Domains.Assemblies.SelectMany(a => a.GetTypes())
            .Where(t => Domains.ModuleOf(t) is not null)
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .SelectMany(m => Stored(m.ReturnType).Select(stored => (Path: $"{t.Name}.{m.Name}", From: Domains.ModuleOf(t)!, Stored: stored))))
            .ToList();

        writes.Should().Contain(write => write.Stored == typeof(Note), "the sweep must find the writes");
        // A type of the shared project has no module: the host's tables (the sign-in sessions a revoke ends) belong to none.
        writes.Where(write => Domains.ModuleOf(write.Stored) is { } owner && owner != write.From)
            .Select(write => $"{write.Path} ({write.From}) writes {write.Stored.Name} ({Domains.ModuleOf(write.Stored)})")
            .Should().BeEmpty("no module adds to, changes or removes from another module's table (ADR 0033)");
    }

    [Fact]
    public void Every_table_is_in_its_modules_schema()
    {
        using var db = new DesignTimeTemplateDbFactory().CreateDbContext([]);
        var tables = db.Model.GetEntityTypes().Select(e => (Type: e.ClrType, Schema: e.GetSchema())).ToList();

        tables.Should().Contain((typeof(Note), NotesDb.Schema), "the sweep must find the tables");
        tables.Where(t => t.Schema != SchemaOf(t.Type)).Select(t => $"{t.Type.Name} is in {t.Schema ?? "no schema"}, not {SchemaOf(t.Type)}")
            .Should().BeEmpty("a module's tables are in its own schema, named in its Models/<Module>Db.cs, and the shared project's in security (ADR 0033)");
        tables.Select(t => t.Schema).Distinct().Should().NotContain(PersistenceSchema.Default, "public is the base schema, for Wolverine's tables and the migration history");
    }

    [Fact]
    public void Every_module_says_which_modules_it_may_use()
    {
        Domains.Modules.Keys.Except(MAY_USE.Keys)
            .Should().BeEmpty("a new module is given the modules it may use in MAY_USE");
        MAY_USE.Keys.Except(Domains.Modules.Keys)
            .Should().BeEmpty("a removed module leaves MAY_USE");
    }

    /// <summary>The schema a module's <c>Models/&lt;Module&gt;Db.cs</c> names, or the host tables' for a type of the shared project.</summary>
    private static string SchemaOf(Type type)
    {
        if (Domains.ModuleOf(type) is not { } module) return HostTables.Schema;
        var db = type.Assembly.GetType($"{Domains.Root}{module}.{module}Db") ?? throw new InvalidOperationException($"{module} has no {module}Db");
        return (string)db.GetField("Schema")!.GetValue(null)!;
    }

    /// <summary>The stored types a return type writes: the T of each storage action or unit of work in it, through tasks and tuples.</summary>
    private static IEnumerable<Type> Stored(Type type)
    {
        if (!type.IsGenericType) return [];
        var definition = type.GetGenericTypeDefinition();
        if (definition == typeof(IStorageAction<>) || definition == typeof(UnitOfWork<>)) return [type.GetGenericArguments()[0]];
        var action = type.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IStorageAction<>));
        return action is not null ? [action.GetGenericArguments()[0]] : type.GetGenericArguments().SelectMany(Stored);
    }
}
