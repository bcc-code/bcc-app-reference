using BccCode.Template.EventModeling;
using JasperFx.Events.EventModeling;

namespace BccCode.Template.Access;

/// <summary>
/// The business processes this module owns, each one step: what the code cannot say about its endpoints in the Event Model
/// (docs/event-model.md). See <see cref="Notes.NotesEventModel"/>.
/// </summary>
public sealed class AccessEventModel : EventModelDefinition
{
    public static readonly BusinessProcess SeeWhatYouMayDo = new("See what you may do", Owner: BusinessProcess.NoOwnerYet);
    public static readonly BusinessProcess SeeThePeople = new("See the people", Owner: BusinessProcess.NoOwnerYet);
    public static readonly BusinessProcess MakeSomeoneAnAdministrator = new("Make someone an administrator", Owner: BusinessProcess.NoOwnerYet);
    public static readonly BusinessProcess TakeTheAdministratorRoleFromSomeone = new("Take the administrator role from someone", Owner: BusinessProcess.NoOwnerYet);
    public static readonly BusinessProcess SeeTheStatistics = new("See the statistics", Owner: BusinessProcess.NoOwnerYet);
    public static readonly BusinessProcess SeeTheBusinessProcesses = new("See the business processes", Owner: BusinessProcess.NoOwnerYet);

    public override void Configure(EventModelBuilder builder)
    {
        builder.Domain("Access").IncludesNamespaceOf<PersonIdentity>();

        builder.Slice("GET /api/me")
            .InChapter(SeeWhatYouMayDo.Name)
            .Actor("Anyone signed in")
            .TriggeredBy("A person opens the app", TriggerKind.Human);

        builder.Slice("GET /api/admin/people")
            .InChapter(SeeThePeople.Name)
            .Actor("Administrator")
            .TriggeredBy("The administrator opens the people who have signed in", TriggerKind.Human);

        builder.Slice("PUT /api/admin/people/{personId}/admin")
            .InChapter(MakeSomeoneAnAdministrator.Name)
            .Actor("Administrator")
            .TriggeredBy("The administrator makes a person an administrator", TriggerKind.Human);

        builder.Slice("DELETE /api/admin/people/{personId}/admin")
            .InChapter(TakeTheAdministratorRoleFromSomeone.Name)
            .Actor("Administrator")
            .TriggeredBy("The administrator takes the role from a person", TriggerKind.Human)
            .Rule("An administrator cannot take the role from themselves")
            .Rule("The person's sessions end with the role");

        builder.Slice("GET /api/admin/stats")
            .InChapter(SeeTheStatistics.Name)
            .Actor("Administrator")
            .TriggeredBy("The administrator opens the statistics", TriggerKind.Human);

        builder.Slice("GET /api/admin/business-processes")
            .InChapter(SeeTheBusinessProcesses.Name)
            .Actor("Administrator")
            .TriggeredBy("The administrator opens the business processes", TriggerKind.Human);
    }
}
