using System.Reflection;
using JasperFx.Events.EventModeling;

namespace BccCode.Template.EventModeling;

/// <summary>
/// A business process (ADR 0034): a chapter of the Event Model, and the role in BCC that owns it (the Event Model has no place
/// for an owner). It is declared once, as a public static field of the Event Model definition of the module that owns it
/// (<c>NotesEventModel.EditANote</c>), which puts its steps in the chapter. A module above the owner that takes a step joins
/// the chapter by reference to that field; the owner puts in the steps of the modules below it.
/// </summary>
public sealed record BusinessProcess(string Name, string Owner)
{
    // shortcut: a placeholder until the business names the owner of each business process; find them by this name.
    /// <summary>The owner of a business process whose owner the business has not named yet.</summary>
    public const string NoOwnerYet = "Not named yet";

    /// <summary>Every business process the modules in the domain projects declare: no list to keep. <c>TemplateDomains.BusinessProcesses</c> is the list.</summary>
    public static IReadOnlyList<BusinessProcess> In(IEnumerable<Assembly> domains)
    {
        return domains.SelectMany(a => a.GetTypes())
            .Where(t => t.IsSubclassOf(typeof(EventModelDefinition)))
            .SelectMany(t => t.GetFields(BindingFlags.Public | BindingFlags.Static).Where(f => f.FieldType == typeof(BusinessProcess)))
            .Select(f => (BusinessProcess)f.GetValue(null)!)
            .OrderBy(p => p.Name, StringComparer.Ordinal)
            .ToList();
    }
}
