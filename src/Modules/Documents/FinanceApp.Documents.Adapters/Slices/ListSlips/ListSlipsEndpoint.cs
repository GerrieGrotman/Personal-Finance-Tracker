using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Documents.Application.Slices.ListSlips;

namespace FinanceApp.Documents.Adapters.Slices.ListSlips;

[RequiresRight(Right.View)]
internal sealed class ListSlipsEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/slips");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken) =>
        EndpointResult.Ok(await sender.Query(ListSlipsQuery.Instance, cancellationToken));
}
