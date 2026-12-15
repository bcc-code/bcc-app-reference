using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
using JasperFx.Events.EventModeling;
using Wolverine.Attributes;
using Wolverine.Runtime;

namespace BccCode.Template.Access;

public sealed record ListBusinessProcessesResponse(IReadOnlyList<BusinessProcessItem> BusinessProcesses);

/// <summary>
/// A business process: a chapter of the Event Model, the role in BCC that owns it, and the slices in it as its steps.
/// <c>id</c> is its name for an address (<c>edit-a-note</c>). <c>version</c> is the start of a hash of the rest but the
/// code's paths: it changes exactly when what the business process says changes, and not when a file moves, so an approval can name the version it approved. The steps
/// come in the order of the links between them, which the Event Model has from the code.
/// </summary>
public sealed record BusinessProcessItem(string Id, string Name, string Owner, string Version, IReadOnlyList<StepItem> Steps, IReadOnlyList<LinkItem> Links);

/// <summary>
/// A step: its slice's name, the module whose code takes it (its domain in the Event Model), what starts it, the role that takes
/// it (null for the system), the screen it is taken from, the code that
/// does it by its module (<c>Notes/EditNote</c>), the messages it publishes, its rules with the
/// examples of each, and the examples that claim no rule.
/// </summary>
public sealed record StepItem(string Name, string Module, string? Trigger, string? Actor, string? Screen, string? Code, IReadOnlyList<string> Publishes, IReadOnlyList<RuleItem> Rules, IReadOnlyList<ExampleItem> Examples);

public sealed record RuleItem(string Text, IReadOnlyList<ExampleItem> Examples);

/// <summary>An example: a specification by its scenario's name, with its steps as the test writes them (<c>Given a note…</c>).</summary>
public sealed record ExampleItem(string Name, IReadOnlyList<string> Steps);

/// <summary>One step leads to the next: the Event Model's link between their slices, by the message that passes (<c>via</c>).</summary>
public sealed record LinkItem(string From, string To, string Via);

/// <summary>
/// One example in business-process-examples.json: a specification by its scenario's name, the slice it specifies, the rule
/// it claims (null for none) and its Given/When/Then steps. The file has them by business process.
/// </summary>
public sealed record ExampleEntry(string Example, string Slice, string? Rule, IReadOnlyList<string> Steps);

/// <summary>
/// The business processes as the Event Model has them, with their examples (ADR 0034). Under <c>/api/admin</c>, so the admin
/// policy applies by convention. The app builds the model from its own code on
/// the first request and keeps it: the code does not change while it runs. The examples are the specifications in the
/// integration tests, which the app does not load, so <c>EventModelTests</c> writes them to business-process-examples.json
/// and fails until it is committed; the build embeds the file, and they are joined onto the model as
/// <c>jasper describe-event-model --specs</c> joins them.
/// </summary>
public static partial class ListBusinessProcessesEndpoint
{
    private const string ROOT = "BccCode.Template.";

    /// <summary>The embedded file's name, which <c>EventModelTests</c> writes.</summary>
    public const string ExamplesFile = "business-process-examples.json";

    private static readonly JsonSerializerOptions EXAMPLES = new(JsonSerializerOptions.Web) { ReadCommentHandling = JsonCommentHandling.Skip };

    // Two first requests at once may both build it; they build the same.
    private static Task<ListBusinessProcessesResponse>? _all;

    [WolverineGet("/api/admin/business-processes")]
    [NonTransactional]   // a read: no transaction and no envelope row to open
    public static async Task<ListBusinessProcessesResponse> ListBusinessProcesses(IWolverineRuntime runtime)
    {
        var build = _all ??= BuildAsync(runtime.Services);
        try
        {
            return await build;
        }
        catch
        {
            // A failed build is not kept, so the next request builds again.
            _ = Interlocked.CompareExchange(ref _all, null, build);
            throw;
        }
    }

    private static async Task<ListBusinessProcessesResponse> BuildAsync(IServiceProvider services)
    {
        // Not the request's token: a cancelled first request would leave a cancelled build for every later one.
        var model = (await EventModelDiscovery.AssembleAsync(services, CancellationToken.None)).Single();
        using var file = typeof(ListBusinessProcessesEndpoint).Assembly.GetManifestResourceStream(ExamplesFile)!;
        var examples = JsonSerializer.Deserialize<Dictionary<string, List<ExampleEntry>>>(file, EXAMPLES)!
            .SelectMany(process => process.Value.Select(e => (Identity: $"{process.Key}/{e.Example}", Entry: e)))
            .ToDictionary(e => e.Identity, e => e.Entry);
        var specifications = examples.Select(e => new SpecificationBindingDescriptor(e.Key) { SliceName = e.Value.Slice, Rule = e.Value.Rule });
        return From(EventModelSpecifications.Link(model, specifications), identity => examples[identity].Steps);
    }

    /// <summary>
    /// The chapters of <paramref name="model"/>, with specifications linked: the slices a module's Models/&lt;Module&gt;EventModel.cs
    /// puts in one. <paramref name="stepsOf"/> gives a specification's steps by its identity; they live in the tests.
    /// </summary>
    public static ListBusinessProcessesResponse From(EventModelDescriptor model, Func<string, IReadOnlyList<string>> stepsOf)
    {
        return new ListBusinessProcessesResponse(model.Slices
            .Where(s => s.Chapter is not null)
            .GroupBy(s => s.Chapter!)
            .OrderBy(c => c.Key, StringComparer.Ordinal)
            .Select(chapter =>
            {
                var links = model.Links.Where(l => chapter.Any(s => s.Name == l.FromSlice) && chapter.Any(s => s.Name == l.ToSlice))
                    .Select(l => new LinkItem(l.FromSlice, l.ToSlice, l.Via?.Name ?? "")).ToList();
                return Item(chapter.Key, TemplateDomains.BusinessProcesses.Single(p => p.Name == chapter.Key).Owner, [.. Ordered(chapter, links).Select(s => new StepItem(
                    s.Name,
                    s.Domain ?? "",
                    s.TriggerLabel,
                    s.Actor?.Name,
                    s.Screen,
                    s.HandlerType is { } code ? Code(code.FullName) : null,
                    [.. s.PublishedMessages.Select(m => m.Name)],
                    [.. s.Rules.Select(r => new RuleItem(r.Text, [.. s.Specifications.Where(x => x.ClaimedRule == r.Text).Select(Example)]))],
                    [.. s.Specifications.Where(x => x.ClaimedRule is null).Select(Example)]))], links);
            })
            .ToList());

        ExampleItem Example(SpecificationDescriptor specification)
        {
            return new ExampleItem(specification.Scenario ?? specification.Identity, stepsOf(specification.Identity));
        }
    }

    /// <summary>
    /// After the steps its links come from: a step's place is the longest way to it along the links. Steps with nothing
    /// between them, such as a person's steps one after another, have no order of their own, so a person's come first.
    /// </summary>
    private static IEnumerable<EventModelSliceDescriptor> Ordered(IEnumerable<EventModelSliceDescriptor> slices, IReadOnlyList<LinkItem> links)
    {
        var depth = slices.ToDictionary(s => s.Name, _ => 0);
        // A round per step is enough for the longest way, and a loop in the links cannot keep it going.
        foreach (var _ in depth.Keys.ToList())
            foreach (var link in links) depth[link.To] = Math.Max(depth[link.To], depth[link.From] + 1);
        return slices.OrderBy(s => depth[s.Name]).ThenBy(s => s.Actor is null).ThenBy(s => s.Name, StringComparer.Ordinal);
    }

    private static BusinessProcessItem Item(string name, string owner, IReadOnlyList<StepItem> steps, IReadOnlyList<LinkItem> links)
    {
        // Where the code is (Code) is left out: moving a file changes nothing an owner approves.
        var hash = SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { name, owner, steps = steps.Select(s => s with { Code = null }), links }));
        return new BusinessProcessItem(NotAlphanumeric().Replace(name.ToLowerInvariant(), "-").Trim('-'), name, owner, Convert.ToHexStringLower(hash)[..8], steps, links);
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NotAlphanumeric();

    /// <summary><c>CreateNoteEndpoint</c> in <c>BccCode.Template.Notes</c> is <c>Notes/CreateNote</c>: its module, then what it does.</summary>
    private static string Code(string fullName)
    {
        var path = fullName.Replace(ROOT, "", StringComparison.Ordinal).Replace('.', '/');
        return path.EndsWith("Endpoint", StringComparison.Ordinal) ? path[..^"Endpoint".Length] : path;
    }
}
