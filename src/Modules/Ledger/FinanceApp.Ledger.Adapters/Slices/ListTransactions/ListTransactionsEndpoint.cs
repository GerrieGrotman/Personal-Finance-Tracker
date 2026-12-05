using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Application.Slices.ListTransactions;

namespace FinanceApp.Ledger.Adapters.Slices.ListTransactions;

[RequiresRight(Right.View)]
internal sealed class ListTransactionsEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/transactions");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        Guid? accountId = ParseGuid(request, "accountId");
        var from = ParseDate(request, "from");
        var to = ParseDate(request, "to");
        request.Query.TryGetValue("text", out var text);
        var rows = await sender.Query(new ListTransactionsQuery(accountId, from, to, text), cancellationToken);
        return EndpointResult.Ok(rows);
    }

    private static Guid? ParseGuid(EndpointRequest request, string key) =>
        request.Query.TryGetValue(key, out var raw) && Guid.TryParse(raw, out var id) ? id : null;

    private static DateOnly? ParseDate(EndpointRequest request, string key) =>
        request.Query.TryGetValue(key, out var raw) && DateOnly.TryParse(raw, out var date) ? date : null;
}
