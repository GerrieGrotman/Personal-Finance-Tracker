using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Application.Slices.ListAccounts;
using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.Ledger.Adapters.Slices.ListAccounts;

[RequiresRight(Right.View)]
internal sealed class ListAccountsEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/accounts");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        request.Query.TryGetValue("displayNameContains", out var term);
        try
        {
            var accounts = await sender.Query(
                new ListAccountsQuery(string.IsNullOrWhiteSpace(term) ? null : term),
                cancellationToken);
            return EndpointResult.Ok(accounts);
        }
        catch (UnauthorizedAccessException ex)
        {
            return EndpointResult.Forbidden(new { code = "ListAccounts.Forbidden", message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return EndpointResult.BadRequest(new { code = "ListAccountsQuery.Invalid", message = ex.Message });
        }
    }
}
