using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Documents.Application.Slices.SuggestSlipMatches;

namespace FinanceApp.Documents.Adapters.Slices.SuggestSlipMatches;

[RequiresRight(Right.View)]
internal sealed class SuggestSlipMatchesEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/slips/{slipId}/matches");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!request.Route.TryGetValue("slipId", out var raw) || !Guid.TryParse(raw, out var slipId))
        {
            return EndpointResult.BadRequest(new { code = "Documents.Slip.Invalid", message = "A slip id is required." });
        }

        return EndpointResult.Ok(await sender.Query(new SuggestSlipMatchesQuery(slipId), cancellationToken));
    }
}
