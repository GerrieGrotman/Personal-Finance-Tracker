using System.Text.Json;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Application.Slices.AddAccount;
using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.Ledger.Adapters.Slices.AddAccount;

[RequiresRight(Right.ManageAccounts)]
internal sealed class AddAccountEndpoint(ISender sender) : IEndpoint
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public EndpointRoute Route => EndpointRoute.Post("/accounts");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        AddAccountRequest? body;
        try
        {
            body = JsonSerializer.Deserialize<AddAccountRequest>(request.Body ?? "", Json);
        }
        catch (JsonException)
        {
            return EndpointResult.BadRequest(new { code = "Ledger.Account.Invalid", message = "The body is not valid JSON." });
        }

        if (body is null)
        {
            return EndpointResult.BadRequest(new { code = "Ledger.Account.Invalid", message = "A body is required." });
        }

        var result = await sender.Send(
            new AddAccountCommand(
                body.DisplayName,
                body.Institution,
                body.Type,
                body.MaskedNumber,
                body.OpeningBalance,
                body.OpeningDate),
            cancellationToken);

        if (result.IsSuccess)
        {
            return EndpointResult.Created(new AddAccountResponse(result.Value.AccountId));
        }

        if (result.Error.Code.EndsWith(".Forbidden", StringComparison.Ordinal))
        {
            return EndpointResult.Forbidden(new { code = result.Error.Code, message = result.Error.Message });
        }

        return EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }
}
