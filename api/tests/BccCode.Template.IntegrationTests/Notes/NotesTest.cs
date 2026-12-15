using AwesomeAssertions.Equivalency;
using BccCode.Template.IntegrationTests.Infrastructure;
using BccCode.Template.Notes;
using Microsoft.AspNetCore.Mvc;

namespace BccCode.Template.IntegrationTests.Notes;

/// <summary>The helpers of the notes tests: a note of a user's own, the stored times and the problem of an answer.</summary>
public abstract class NotesTest(AppFixture fixture) : AppTest(fixture)
{
    // A write returns the clock's time to 100 ns; Postgres stores microseconds, so a later read can be up to 1 µs earlier.
    protected static EquivalencyOptions<T> StoredTimes<T>(EquivalencyOptions<T> options)
    {
        return options
            .Using<DateTimeOffset>(ctx => ctx.Subject.Should().BeCloseTo(ctx.Expectation, TimeSpan.FromMicroseconds(1)))
            .WhenTypeIs<DateTimeOffset>();
    }

    protected async Task<CreateNoteResponse> CreateAsync(TestUser user, string title = "Title", string body = "Body")
    {
        var result = await Host.Scenario(s =>
        {
            s.As(user);
            s.Post.Json(new CreateNoteRequest(title, body)).ToUrl("/api/notes");
            s.StatusCodeShouldBe(201);
        });
        return (await result.ReadAsJsonAsync<CreateNoteResponse>())!;
    }

    protected static async Task<ProblemDetails> ProblemAsync(IScenarioResult result)
    {
        return (await result.ReadAsJsonAsync<ProblemDetails>())!;
    }

}
