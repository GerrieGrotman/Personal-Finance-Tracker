using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Application.Slices.RemoveCard;

namespace FinanceApp.Ledger.Adapters.Slices.RemoveCard;

[RequiresRight(Right.ManageAccounts)]
internal sealed class RemoveCardEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Delete("/cards/{cardId}");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!request.Route.TryGetValue("cardId", out var raw) || !Guid.TryParse(raw, out var cardId))
        {
            return EndpointResult.BadRequest(new { code = "Ledger.Card.Invalid", message = "A card id is required." });
        }

        var result = await sender.Send(new RemoveCardCommand(cardId), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { cardId = result.Value.CardId })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }
}
