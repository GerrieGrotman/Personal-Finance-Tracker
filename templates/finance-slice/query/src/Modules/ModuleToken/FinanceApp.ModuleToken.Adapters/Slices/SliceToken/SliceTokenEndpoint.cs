using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.ModuleToken.Application.Slices.SliceToken;

namespace FinanceApp.ModuleToken.Adapters.Slices.SliceToken;

[RequiresRight(Right.View)]
internal sealed class SliceTokenEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/module-token/slice-token");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        var items = await sender.Query(new SliceTokenQuery(null), cancellationToken);
        return EndpointResult.Ok(items);
    }
}
