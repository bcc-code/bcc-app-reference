using System.Reflection;
using BccCode.Template.Access;
using Wolverine.Http;

namespace BccCode.Template.ArchitectureTests;

/// <summary>
/// Code is found by place (ADR 0033). Every folder in a domain project is a module, laid out as in bcc-core and BCC Event
/// Planner: an endpoint that changes something is in <c>Commands/</c>, one that reads in <c>Queries/</c>, a message handler in
/// <c>Handlers/</c>, and the rest in <c>Models/</c>, directly in the module or in an area of it (<c>Access/People/Commands/</c>).
/// A module has one namespace, so the folders are not in it; these tests check them.
/// </summary>
public sealed class ModulesLayoutTests
{
    [Fact]
    public void Every_endpoint_is_in_a_module()
    {
        var endpoints = TemplateAssemblies.All
            .SelectMany(a => a.GetTypes())
            .Where(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                .Any(m => m.GetCustomAttributes<WolverineHttpMethodAttribute>().Any()))
            .ToList();

        endpoints.Should().Contain(typeof(ListPeopleEndpoint), "the sweep must find the endpoints");
        endpoints.Where(t => Domains.ModuleOf(t) is null).Select(t => t.FullName)
            .Should().BeEmpty("an endpoint goes in a module, a folder of a domain project, never in the shared project or the host");
    }

    [Fact]
    public void Every_file_of_a_module_is_in_the_folder_for_what_it_holds()
    {
        var files = Domains.Files();

        files.Select(f => $"{f.Module}/{f.Path}").Should().Contain("Access/People/Queries/ListPeople.cs", "the sweep must find the endpoints");
        files.Where(f => Kind(f.Path) != Holds(f.Lines)).Select(f => $"{f.Module}/{f.Path} holds {Holds(f.Lines)}")
            .Should().BeEmpty("a [WolverineGet] endpoint goes in Queries/, another endpoint in Commands/, a [WolverineHandler] in Handlers/, " +
                "and an entity, a message or logic the endpoints share in Models/, directly in the module or in one area of it");
    }

    [Fact]
    public void Every_file_of_a_module_is_in_the_modules_namespace()
    {
        var files = Domains.Files();

        files.Should().NotBeEmpty("the sweep must find the modules");
        files.Where(f => !f.Lines.Contains($"namespace {Domains.Root}{f.Module};")).Select(f => $"{f.Module}/{f.Path}")
            .Should().BeEmpty("a module has one namespace, BccCode.Template.<Module>, for every folder in it: the OpenAPI tag and these tests read the module from it");
    }

    [Fact]
    public void Every_module_says_what_it_is_for()
    {
        Domains.Modules.Should().NotBeEmpty("the sweep must find the modules");
        Domains.Modules.Where(m => !SaysWhatItIsFor(m.Key, m.Value)).Select(m => m.Key)
            .Should().BeEmpty("a module has a README.md: a '# <Module>' heading, then a paragraph on what it is for");
    }

    private static bool SaysWhatItIsFor(string module, string folder)
    {
        var readme = Path.Combine(folder, "README.md");
        if (!File.Exists(readme)) return false;
        var lines = File.ReadAllLines(readme);
        return lines.FirstOrDefault() == $"# {module}" && lines.Skip(1).SkipWhile(string.IsNullOrWhiteSpace).FirstOrDefault() is { } first && !first.StartsWith('#');
    }

    /// <summary>The folder a file is in by what it holds: <c>Commands/CreateNote.cs</c> or <c>People/Queries/ListPeople.cs</c>; null anywhere else. <c>Models/</c> may have folders of its own.</summary>
    private static string? Kind(string path)
    {
        var folders = path.Split('/')[..^1];
        return folders.Take(2).FirstOrDefault(Domains.Kinds.Contains);
    }

    /// <summary>What a file holds, by the Wolverine attribute in it: [WolverineGet] and the like on an endpoint, [WolverineHandler] on a handler.</summary>
    private static string Holds(string[] lines)
    {
        return lines.Any(l => l.Contains("[WolverineHandler", StringComparison.Ordinal)) ? "Handlers"
            : lines.Any(l => l.Contains("[WolverineGet", StringComparison.Ordinal)) ? "Queries"
            : lines.Any(l => l.Contains("[Wolverine", StringComparison.Ordinal)) ? "Commands"
            : "Models";
    }
}
