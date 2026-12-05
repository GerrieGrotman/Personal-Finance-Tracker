using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Application.Slices.ListCards;

namespace FinanceApp.Ledger.Adapters.Slices.ListCards;

[RequiresRight(Right.View)]
internal sealed class ListCardsEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/cards");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        Guid? accountId = request.Query.TryGetValue("accountId", out var raw) && Guid.TryParse(raw, out var id) ? id : null;
        var cards = await sender.Query(new ListCardsQuery(accountId), cancellationToken);
        return EndpointResult.Ok(cards);
    }
}
