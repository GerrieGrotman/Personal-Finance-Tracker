using System.Text.Json;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Application.Slices.ShareAccount;
using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.Ledger.Adapters.Slices.ShareAccount;

[RequiresRight(Right.ManageAccounts)]
internal sealed class ShareAccountEndpoint(ISender sender) : IEndpoint
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public EndpointRoute Route => EndpointRoute.Post("/account-shares");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.Deserialize<ShareAccountRequest>(request.Body ?? "", Json);
        if (body is null)
        {
            return EndpointResult.BadRequest(new { code = "Ledger.Account.Invalid", message = "A body is required." });
        }

        var result = await sender.Send(new ShareAccountCommand(body.AccountId, body.GranteeUserId, body.Level), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { accountId = result.Value.AccountId, level = result.Value.Level })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }
}
