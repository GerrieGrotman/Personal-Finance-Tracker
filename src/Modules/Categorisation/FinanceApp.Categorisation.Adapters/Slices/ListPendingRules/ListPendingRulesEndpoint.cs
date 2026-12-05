using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Categorisation.Application.Slices.ListPendingRules;

namespace FinanceApp.Categorisation.Adapters.Slices.ListPendingRules;

[RequiresRight(Right.View)]
internal sealed class ListPendingRulesEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/rules/pending");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken) =>
        EndpointResult.Ok(await sender.Query(ListPendingRulesQuery.Instance, cancellationToken));
}
