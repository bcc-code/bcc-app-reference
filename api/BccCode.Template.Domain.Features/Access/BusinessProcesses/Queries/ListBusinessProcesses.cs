using BccCode.BusinessProcesses;
using Wolverine.Attributes;

namespace BccCode.Template.Access;

public sealed record ListBusinessProcessesResponse(IReadOnlyList<BusinessProcessItem> BusinessProcesses);

/// <summary>
/// The business processes, with their steps, rules and examples, as <see cref="BusinessProcessCatalog"/> builds them from the
/// app's code and business-process-examples.json, which <c>EventModelTests</c> writes (ADR 0034). Under <c>/api/admin</c>, so the
/// admin policy applies by convention.
/// </summary>
public static class ListBusinessProcessesEndpoint
{
    [WolverineGet("/api/admin/business-processes")]
    [NonTransactional]   // a read: no transaction and no envelope row to open
    public static async Task<ListBusinessProcessesResponse> ListBusinessProcesses(BusinessProcessCatalog catalog)
    {
        return new(await catalog.ListAsync());
    }
}
