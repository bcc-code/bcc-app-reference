using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using BccCode.Template.Access;
using BccCode.Template.IntegrationTests.Infrastructure;
using Bobcat;
using JasperFx.Events.EventModeling;
using Wolverine.Configuration.EventModeling;

namespace BccCode.Template.IntegrationTests.Access.BusinessProcesses;

/// <summary>
/// The Event Model: what Wolverine derives from the endpoints and handlers, what each module's Models/&lt;Module&gt;EventModel.cs
/// declares, and the Bobcat specifications in these tests (<c>[BobcatSpec]</c>), joined as
/// <c>jasper describe-event-model --specs</c> joins them. A business process is a chapter, and its steps may leave nothing
/// open: a rule without an example, a specification that matches no rule, a declaration the code contradicts, a step no
/// code takes. The test
/// writes the chapters to docs/event-model.md and the examples, which the app cannot see, to business-process-examples.json,
/// and fails until both are committed, so a change to a business process shows as a diff in the pull request.
/// </summary>
public sealed class EventModelTests(AppFixture fixture) : AppTest(fixture)
{
    private static readonly JsonSerializerOptions JSON = new(JsonSerializerOptions.Web) { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull };

    [Fact]
    public async Task The_business_processes_leave_nothing_open_and_are_committed()
    {
        var model = EventModelSpecifications.Link(
            (await EventModelDiscovery.AssembleAsync(Host.Services, TestContext.Current.CancellationToken)).Single(),
            SpecificationManifest.In(typeof(EventModelTests).Assembly));
        var chapters = model with { Slices = [.. model.Slices.Where(s => s.Chapter is not null)] };
        var all = new EventModelReportFilter(null, null, false);

        model.Slices.Where(s => s.Chapter is null).Select(s => $"{s.Domain} / {s.Name}")
            .Should().BeEmpty("every endpoint and handler is a step of a business process, which may be that one step alone");
        var steps = EventModelReport.Slices(chapters, all);
        steps.SelectMany(s => s.Hotspots.Select(h => $"{s.Chapter} / {s.Heading}: {h}"))
            .Should().BeEmpty("a step of a business process has an example of each rule, and nothing open");
        TemplateDomains.BusinessProcesses.Select(p => p.Name).Should().OnlyHaveUniqueItems("a business process is declared once");
        chapters.Slices.Select(s => s.Chapter!).Distinct().Should().BeEquivalentTo(TemplateDomains.BusinessProcesses.Select(p => p.Name),
            "every chapter is a business process a module declares, with its owner, and every business process has steps");
        chapters.Slices.Where(s => s.Domain is null).Select(s => $"{s.Chapter} / {s.Name}")
            .Should().BeEmpty("every step is in its module's domain, which the module's Models/<Module>EventModel.cs declares");
        // Event Modeling lets a step be declared before it is built; a business process here has none, so a removed handler fails.
        steps.Where(s => !s.Implemented).Select(s => $"{s.Chapter} / {s.Heading}")
            .Should().BeEmpty("every step of a business process is built: an endpoint or a handler takes it");

        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "BccCode.Template.slnx"))) directory = directory.Parent;
        directory.Should().NotBeNull("the tests run in a checkout");
        // The Given/When/Then comments of a [BobcatSpec] test, which Bobcat's generator registers in this assembly.
        var processes = ListBusinessProcessesEndpoint.From(chapters, identity => [.. DeclaredSteps.For(identity).Select(s => $"{s.Keyword} {s.Text}")]).BusinessProcesses;
        processes.Select(p => p.Id).Should().OnlyHaveUniqueItems("a business process is found by its id");
        var archive = processes.Single(p => p.Id == "archive-a-note");
        archive.Steps.Select(s => s.Name).Should().Equal(["ArchiveNoteRequest", nameof(BccCode.Template.Notes.NoteArchivedMessage)],
            "a step comes after the step whose message starts it");
        // The version leaves out where the code is (ADR 0034): the same model without it gives the same versions.
        var withoutCode = ListBusinessProcessesEndpoint.From(chapters with { Slices = [.. chapters.Slices.Select(s => s with { HandlerType = null })] },
            identity => [.. DeclaredSteps.For(identity).Select(s => $"{s.Keyword} {s.Text}")]);
        withoutCode.BusinessProcesses.Select(p => p.Version).Should().Equal(processes.Select(p => p.Version), "moving a file changes no version");
        processes.SelectMany(p => p.Steps).SelectMany(s => s.Rules.SelectMany(r => r.Examples).Concat(s.Examples)).Where(e => e.Steps.Count == 0).Select(e => e.Name)
            .Should().BeEmpty("an example says its steps, as // Given, // When and // Then comments in its test");
        var stale = new List<string>();
        await WriteAsync(Path.Combine(directory!.FullName, "docs", "event-model.md"), string.Join('\n',
        [
            "# Event Model",
            "",
            "The business processes: the chapters of the Event Model, with the role in BCC that owns each and its version (a hash of what it says), as `jasper describe-event-model --specs` reports them. Written by `EventModelTests` from what Wolverine derives from the endpoints and handlers, what each module's `Models/<Module>EventModel.cs` declares (the business processes it owns, and its slices), and the specifications in the integration tests (`[BobcatSpec]`); do not edit it by hand. When any of them changes, the integration tests rewrite it and fail until it is committed.",
            "",
            "| Business process | Owner | Version |",
            "|---|---|---|",
            .. processes.Select(p => $"| {p.Name} | {p.Owner} | `{p.Version}` |"),
            "",
            "```text",
            EventModelReport.Plain(chapters, all).TrimEnd(),
            "```",
            "",
        ]));
        var examples = processes.ToDictionary(p => p.Name, p => p.Steps
            .SelectMany(step => step.Rules.SelectMany(rule => rule.Examples.Select(e => new ExampleEntry(e.Name, step.Name, rule.Text, e.Steps)))
                .Concat(step.Examples.Select(e => new ExampleEntry(e.Name, step.Name, null, e.Steps))))
            .ToList())
            .Where(p => p.Value.Count > 0).ToDictionary();
        await WriteAsync(Path.Combine(directory.FullName, "api", "BccCode.Template.Domain.Features", "Access", "BusinessProcesses", ListBusinessProcessesEndpoint.ExamplesFile), string.Join('\n',
        [
            "// The examples of each business process: the [BobcatSpec] integration tests, with the slice each specifies, the rule it",
            "// claims and its Given/When/Then comments. Written by EventModelTests, which fails until it is committed; do not edit it",
            "// by hand. The app builds the rest of each business process from its own code on the first request",
            "// (ListBusinessProcessesEndpoint) and joins these on, as the tests are not part of the app.",
            JsonSerializer.Serialize(examples, JSON),
            "",
        ]));

        stale.Should().BeEmpty("they were out of date and have been rewritten: commit them");

        // The app builds the same from its own code and the file as this test does from the specifications themselves.
        var served = await Host.Scenario(s => { s.As(TestUser.NewAdmin()); s.Get.Url("/api/admin/business-processes"); });
        (await served.ReadAsJsonAsync<ListBusinessProcessesResponse>())!.BusinessProcesses.Should().BeEquivalentTo(processes, o => o.WithStrictOrdering());

        async Task WriteAsync(string path, string content)
        {
            var committed = File.Exists(path) ? (await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken)).ReplaceLineEndings("\n") : null;
            if (committed == content) return;
            await File.WriteAllTextAsync(path, content, TestContext.Current.CancellationToken);
            stale.Add(Path.GetRelativePath(directory.FullName, path));
        }
    }
}
