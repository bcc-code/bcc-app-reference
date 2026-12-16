using BccCode.BusinessProcesses;
using BccCode.BusinessProcesses.Testing;
using BccCode.Template.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace BccCode.Template.IntegrationTests.Access.BusinessProcesses;

/// <summary>
/// The business processes leave nothing open, and the files written from them are committed (<see cref="BusinessProcessChecks"/>,
/// ADR 0034): docs/event-model.md, and the examples the app embeds from these tests' <c>[BobcatSpec]</c> specifications.
/// </summary>
public sealed class EventModelTests(AppFixture fixture) : AppTest(fixture)
{
    [Fact]
    public async Task The_business_processes_leave_nothing_open_and_are_committed()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "BccCode.Template.slnx"))) directory = directory.Parent;
        directory.Should().NotBeNull("the tests run in a checkout");

        var open = await BusinessProcessChecks.RunAsync(Host.Services, typeof(EventModelTests).Assembly,
            Path.Combine(directory!.FullName, "docs", "event-model.md"),
            Path.Combine(directory.FullName, "api", "BccCode.Template.Domain.Features", "Access", "BusinessProcesses", BusinessProcessCatalog.ExamplesFile),
            TestContext.Current.CancellationToken);

        // Joined, as a collection's failure shows only its first item.
        string.Join('\n', open).Should().BeEmpty("a business process leaves nothing open, and a file written again is committed (the business-processes skill)");
    }

    [Fact]
    public async Task Archiving_a_note_is_one_business_process_from_the_endpoint_to_the_handler_of_its_message()
    {
        var processes = await Host.Services.GetRequiredService<BusinessProcessCatalog>().ListAsync();

        processes.Single(p => p.Id == "archive-a-note").Steps.Select(s => s.Name)
            .Should().Equal(["ArchiveNoteRequest", nameof(BccCode.Template.Notes.NoteArchivedMessage)], "the handler's step follows the step whose message starts it");
    }
}
