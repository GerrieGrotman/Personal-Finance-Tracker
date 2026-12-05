using System.Text.Json;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Application.Slices.AddCard;
using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.Ledger.Adapters.Slices.AddCard;

[RequiresRight(Right.ManageAccounts)]
internal sealed class AddCardEndpoint(ISender sender) : IEndpoint
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public EndpointRoute Route => EndpointRoute.Post("/cards");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.Deserialize<AddCardRequest>(request.Body ?? "", Json);
        if (body is null)
        {
            return EndpointResult.BadRequest(new { code = "Ledger.Card.Invalid", message = "A body is required." });
        }

        var result = await sender.Send(new AddCardCommand(body.AccountId, body.Last4, body.Label), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Created(new AddCardResponse(result.Value.CardId))
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }
}
