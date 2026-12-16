using BccCode.Template.Access;
using BccCode.Template.Api.Auth;
using BccCode.Template.IntegrationTests.Infrastructure;
using BccCode.Template.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace BccCode.Template.IntegrationTests.Access.People;

/// <summary>The helpers of the tests of the people list and the admin role: signed-in people, calls as one of them, and the stored grants.</summary>
public abstract class AdminPeopleTest(AppFixture fixture) : AppTest(fixture)
{
    protected static CancellationToken Ct => TestContext.Current.CancellationToken;

    protected SignInPeople SignIns => Host.Services.GetRequiredService<SignInPeople>();

    // A Signon person whose session (sub = person id, iss = the test issuer) is the one TestSessions makes, so a revoke finds it.
    protected Task<SignedInPerson> SignedInAsync(TestUser user)
    {
        return SignIns.RecordAsync(new SignInRequest(AuthProviders.BccSignon, TestOidc.Issuer, user.PersonId.ToString(), user.Name, user.PersonId, user.PersonId.ToString()), Ct);
    }

    protected async Task<(TestUser Admin, TestUser Target)> AdminAndTargetAsync(string targetName = "Target Person")
    {
        var admin = TestUser.New("Admin Caller", "admin");
        var target = TestUser.New(targetName);
        await SignedInAsync(admin);
        await SignedInAsync(target);
        return (admin, target);
    }

    protected Task<IScenarioResult> SendAsync(TestUser caller, HttpMethod method, string url, int status)
    {
        return Host.Scenario(s =>
        {
            s.As(caller);
            if (method == HttpMethod.Put) s.Put.Url(url);
            else if (method == HttpMethod.Delete) s.Delete.Url(url);
            else s.Get.Url(url);
            s.StatusCodeShouldBe(status);
        });
    }

    protected async Task<IReadOnlyList<PersonItem>> ListAsync(TestUser caller, string query = "")
    {
        var result = await SendAsync(caller, HttpMethod.Get, "/api/admin/people" + query, 200);
        return (await result.ReadAsJsonAsync<ListPeopleResponse>())!.People;
    }

    protected static string AdminUrl(Guid personId)
    {
        return $"/api/admin/people/{personId}/admin";
    }

    protected async Task<RoleGrant?> GrantOfAsync(Guid personId)
    {
        await using var db = Fixture.NewDb();
        return await db.RoleGrants.AsNoTracking().SingleOrDefaultAsync(g => g.PersonId == personId, Ct);
    }

    protected async Task<int> GrantCountAsync()
    {
        await using var db = Fixture.NewDb();
        return await db.RoleGrants.CountAsync(Ct);
    }
}
