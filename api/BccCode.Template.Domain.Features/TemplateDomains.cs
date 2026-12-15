using System.Reflection;
using BccCode.Template.EventModeling;
using BccCode.Template.Notes;

namespace BccCode.Template;

/// <summary>
/// The domain projects, written once (ADR 0033): Wolverine finds their endpoints, handlers and messages, the database
/// context builds its model from their entity configurations, and the business processes are found in them (ADR 0034). It is in this project because this is the one that refers to
/// the other: the host, the seeder and the tests all read it from here.
/// </summary>
public static class TemplateDomains
{
    public static IReadOnlyList<Assembly> Assemblies { get; } =
    [
        typeof(NotesDb).Assembly,           // BccCode.Template.Domain.Core
        typeof(TemplateDomains).Assembly,   // BccCode.Template.Domain.Features
    ];

    /// <summary>Every business process the modules declare.</summary>
    public static IReadOnlyList<BusinessProcess> BusinessProcesses { get; } = BusinessProcess.In(Assemblies);
}
