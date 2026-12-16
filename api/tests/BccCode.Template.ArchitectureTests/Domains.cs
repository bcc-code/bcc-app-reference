using System.Reflection;

namespace BccCode.Template.ArchitectureTests;

/// <summary>
/// The domain projects as the module rules read them (ADR 0033): their assemblies, and their source in the checkout. Every folder
/// in a domain project is a module, and a module's types are in the one namespace <c>BccCode.Template.&lt;Module&gt;</c>.
/// </summary>
internal static class Domains
{
    public const string Root = "BccCode.Template.";

    /// <summary>The folders a module's files are in, directly or in an area (<c>Access/People/Commands</c>).</summary>
    public static readonly string[] Kinds = ["Commands", "Queries", "Handlers", "Models"];

    public static IReadOnlyList<Assembly> Assemblies => TemplateDomains.Assemblies;

    /// <summary>The checkout's root, where the solution file is.</summary>
    public static string Repository { get; } = FindRepository();

    /// <summary>Each module's folder by its name, from the domain projects' folders.</summary>
    public static IReadOnlyDictionary<string, string> Modules { get; } = Assemblies
        .SelectMany(a => Directory.GetDirectories(Path.Combine(Repository, "api", a.GetName().Name!)))
        .Where(d => Path.GetFileName(d) is not ("bin" or "obj"))
        .ToDictionary(d => Path.GetFileName(d), d => d);

    /// <summary>The module of a type in a domain project, the namespace segment after the root; null for a type of the shared project or the host.</summary>
    public static string? ModuleOf(Type type)
    {
        return Assemblies.Contains(type.Assembly) ? ModuleOf(type.Namespace) : null;
    }

    /// <summary>The module a namespace is in or below; null for one that is no module's (<c>BccCode.Template.Persistence</c>).</summary>
    public static string? ModuleOf(string? @namespace)
    {
        var module = @namespace?.StartsWith(Root, StringComparison.Ordinal) == true ? @namespace[Root.Length..].Split('.')[0] : null;
        return module is not null && Modules.ContainsKey(module) ? module : null;
    }

    /// <summary>Every source file of every module: its module, its path in the module with forward slashes, and its lines.</summary>
    public static List<(string Module, string Path, string[] Lines)> Files()
    {
        return Modules
            .SelectMany(m => Directory.GetFiles(m.Value, "*.cs", SearchOption.AllDirectories)
                .Where(file => !file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
                .Select(file => (m.Key, Path.GetRelativePath(m.Value, file).Replace(Path.DirectorySeparatorChar, '/'), File.ReadAllLines(file))))
            .ToList();
    }

    private static string FindRepository()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "BccCode.Template.slnx"))) directory = directory.Parent;
        return directory?.FullName ?? throw new InvalidOperationException("The tests run in a checkout with the source.");
    }
}
