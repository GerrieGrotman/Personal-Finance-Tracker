using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Application.Slices.ListStatements;

namespace FinanceApp.Ledger.Adapters.Slices.ListStatements;

[RequiresRight(Right.View)]
internal sealed class ListStatementsEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/statements");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        Guid? accountId = request.Query.TryGetValue("accountId", out var raw) && Guid.TryParse(raw, out var id) ? id : null;
        return EndpointResult.Ok(await sender.Query(new ListStatementsQuery(accountId), cancellationToken));
    }
}
