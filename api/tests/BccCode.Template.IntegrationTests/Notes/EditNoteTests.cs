using BccCode.Template.IntegrationTests.Infrastructure;
using BccCode.Template.Notes;
using Bobcat;
using Bobcat.Xunit;

namespace BccCode.Template.IntegrationTests.Notes;

/// <summary>
/// The examples of the business process <c>Edit a note</c> (docs/event-model.md, ADR 0034): each <c>[BobcatSpec]</c> is an example
/// of the rule it names, or of the step as a whole, and its comments are its steps.
/// </summary>
[BobcatFeature("Edit a note")]
public sealed class EditNoteTests(AppFixture fixture) : NotesTest(fixture)
{
    [BobcatSpec(typeof(EditNoteRequest))]
    public async Task The_owner_changes_a_note_and_its_version_moves_on()
    {
        // Given a note of the owner's, at version 1
        var user = TestUser.New();
        var note = await CreateAsync(user, "Old", "Old body");

        // When the owner changes its title and text
        var result = await Host.Scenario(s =>
        {
            s.As(user);
            s.Post.Json(new EditNoteRequest("New", "New body", note.Version)).ToUrl($"/api/notes/{note.Id}/edit");
            s.StatusCodeShouldBeOk();
        });

        // Then the note has the new title and text, at version 2
        var edited = (await result.ReadAsJsonAsync<EditNoteResponse>())!;
        edited.Should().Match<EditNoteResponse>(n => n.Title == "New" && n.Body == "New body" && n.Version == 2);
        edited.CreatedAt.Should().BeCloseTo(note.CreatedAt, TimeSpan.FromMicroseconds(1));
        var read = await Host.Scenario(s => { s.As(user); s.Get.Url($"/api/notes/{note.Id}"); });
        (await read.ReadAsJsonAsync<GetNoteResponse>()).Should().BeEquivalentTo(edited, StoredTimes);
    }


    [BobcatSpec(typeof(EditNoteRequest), Rule = "An edit of an older version than the stored one changes nothing")]
    public async Task An_edit_of_a_version_someone_has_changed_since_changes_nothing()
    {
        // Given a note that was changed after the owner read it
        var user = TestUser.New();
        var note = await CreateAsync(user, "Mine");
        await Host.Scenario(s => { s.As(user); s.Post.Json(new EditNoteRequest("Newer", "", note.Version)).ToUrl($"/api/notes/{note.Id}/edit"); });

        // When the owner saves an edit of the version they read
        var stale = await Host.Scenario(s =>
        {
            s.As(user);
            s.Post.Json(new EditNoteRequest("Lost update", "", note.Version)).ToUrl($"/api/notes/{note.Id}/edit");
            s.StatusCodeShouldBe(409);
        });

        // Then the edit is refused, with the message to reload, and the note keeps the newer change
        (await ProblemAsync(stale)).Extensions["key"]!.ToString().Should().Be("errors.note.staleVersion");
        var read = await Host.Scenario(s => { s.As(user); s.Get.Url($"/api/notes/{note.Id}"); });
        (await read.ReadAsJsonAsync<GetNoteResponse>())!.Title.Should().Be("Newer");
    }
}
