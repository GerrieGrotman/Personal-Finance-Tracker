using System.Text.Json;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Application.Slices.RecordBalance;
using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.Ledger.Adapters.Slices.RecordBalance;

[RequiresRight(Right.ManageAccounts)]
internal sealed class RecordBalanceEndpoint(ISender sender) : IEndpoint
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public EndpointRoute Route => EndpointRoute.Post("/balances");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.Deserialize<RecordBalanceRequest>(request.Body ?? "", Json);
        if (body is null)
        {
            return EndpointResult.BadRequest(new { code = "Ledger.Balance.Invalid", message = "A date and a balance are required." });
        }

        var result = await sender.Send(new RecordBalanceCommand(body.AccountId, body.Date, body.Balance), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { accountId = result.Value.AccountId, date = result.Value.Date })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }
}
