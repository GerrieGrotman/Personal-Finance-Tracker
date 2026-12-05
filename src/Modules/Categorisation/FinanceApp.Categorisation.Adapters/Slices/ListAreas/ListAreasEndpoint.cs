using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Categorisation.Application.Slices.ListAreas;

namespace FinanceApp.Categorisation.Adapters.Slices.ListAreas;

[RequiresRight(Right.View)]
internal sealed class ListAreasEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/areas");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken) =>
        EndpointResult.Ok(await sender.Query(ListAreasQuery.Instance, cancellationToken));
}
