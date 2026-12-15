using System.Reflection;
using BccCode.Template.Persistence;

namespace BccCode.Template.ArchitectureTests;

/// <summary>
/// The application assemblies the rules scan (ADR 0033): the shared project <c>BccCode.Template.Shared</c> (the database context,
/// what every module may use), the domain projects <c>BccCode.Template.Domain.Core</c> and <c>.Domain.Features</c> (the modules:
/// slices, handlers and messages), and the host <c>BccCode.Template.Api</c> (composition, sign-in, HTTP plumbing). Hosted
/// services and logging classes could be in any of them.
/// </summary>
public static class TemplateAssemblies
{
    /// <summary>The shared project and the domain projects: everything below the host.</summary>
    public static IReadOnlyList<Assembly> Features { get; } = [typeof(TemplateDb).Assembly, .. TemplateDomains.Assemblies];

    public static Assembly Host { get; } = typeof(Program).Assembly;

    public static IReadOnlyList<Assembly> All { get; } = [.. Features, Host];
}

public class TemplateAssembliesTests
{
    [Fact]
    public void The_scan_finds_the_shared_and_domain_projects_and_the_host()
    {
        TemplateAssemblies.Features.Select(a => a.GetName().Name)
            .Should().Equal("BccCode.Template.Shared", "BccCode.Template.Domain.Core", "BccCode.Template.Domain.Features");
        TemplateAssemblies.Host.GetName().Name.Should().Be("BccCode.Template.Api");
    }
}
