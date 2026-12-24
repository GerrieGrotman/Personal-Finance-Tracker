using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Application.Slices.ListStatementGaps;

namespace FinanceApp.Ledger.Adapters.Slices.ListStatementGaps;

[RequiresRight(Right.View)]
internal sealed class ListStatementGapsEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/statement-gaps");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        Guid? accountId = request.Query.TryGetValue("accountId", out var raw) && Guid.TryParse(raw, out var id) ? id : null;
        return EndpointResult.Ok(await sender.Query(new ListStatementGapsQuery(accountId), cancellationToken));
    }
}
