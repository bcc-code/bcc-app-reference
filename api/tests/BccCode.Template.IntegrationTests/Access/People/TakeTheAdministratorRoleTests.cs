using BccCode.Template.IntegrationTests.Infrastructure;
using Bobcat;
using Bobcat.Xunit;
using Microsoft.AspNetCore.Mvc;

namespace BccCode.Template.IntegrationTests.Access.People;

/// <summary>
/// The examples of the business process <c>Take the administrator role from someone</c> (docs/event-model.md, ADR 0034): each
/// <c>[BobcatSpec]</c> is an example of the rule it names, and its comments are its steps.
/// </summary>
[BobcatFeature("Take the administrator role from someone")]
public sealed class TakeTheAdministratorRoleTests(AppFixture fixture) : AdminPeopleTest(fixture)
{
    // The step has no request type, so it is named by its route, as AccessEventModel names it.
    private const string REVOKE = "DELETE /api/admin/people/{personId}/admin";

    [BobcatSpec(SliceName = REVOKE, Rule = "The person's sessions end with the role")]
    public async Task The_role_is_taken_and_the_persons_sessions_end_but_the_administrators_do_not()
    {
        // Given an administrator, and a person who is an administrator and signed in
        var (admin, target) = await AdminAndTargetAsync();
        await SendAsync(admin, HttpMethod.Put, AdminUrl(target.PersonId), 204);
        var targetCookie = await TestSessions.CreateAsync(Host, target);
        await Host.Scenario(s => { s.WithRequestHeader("Cookie", targetCookie); s.Get.Url("/api/me"); s.StatusCodeShouldBeOk(); });

        // When the administrator takes the role from the person
        await SendAsync(admin, HttpMethod.Delete, AdminUrl(target.PersonId), 204);

        // Then the person is signed out and no longer an administrator, and the administrator is still signed in
        await Host.Scenario(s => { s.WithRequestHeader("Cookie", targetCookie); s.Get.Url("/api/me"); s.StatusCodeShouldBe(401); });
        await SendAsync(admin, HttpMethod.Get, "/api/me", 200);
        (await ListAsync(admin)).Single(p => p.PersonId == target.PersonId).IsAdmin.Should().BeFalse();
        var grant = await GrantOfAsync(target.PersonId);
        (grant!.RevokedBy, grant.RevokedAt is not null, grant.Version).Should().Be((admin.PersonId, true, 2));
        (await SignedInAsync(target)).Roles.Should().BeEmpty();
    }

    [BobcatSpec(SliceName = REVOKE, Rule = "An administrator cannot take the role from themselves")]
    public async Task An_administrator_who_takes_the_role_from_themselves_is_refused()
    {
        // Given an administrator with a stored grant of the role
        var (admin, _) = await AdminAndTargetAsync();
        await SendAsync(admin, HttpMethod.Put, AdminUrl(admin.PersonId), 204);

        // When the administrator takes the role from themselves
        var result = await SendAsync(admin, HttpMethod.Delete, AdminUrl(admin.PersonId), 400);

        // Then it is refused, with the message why, and the administrator keeps the role
        var problem = (await result.ReadAsJsonAsync<ProblemDetails>())!;
        problem.Extensions["key"]!.ToString().Should().Be("errors.admin.cannotRevokeSelf");
        (await GrantOfAsync(admin.PersonId))!.RevokedAt.Should().BeNull();
        await SendAsync(admin, HttpMethod.Get, "/api/me", 200);
    }
}
