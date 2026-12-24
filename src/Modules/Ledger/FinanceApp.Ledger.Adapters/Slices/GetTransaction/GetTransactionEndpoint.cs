using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Application.Slices.GetTransaction;

namespace FinanceApp.Ledger.Adapters.Slices.GetTransaction;

[RequiresRight(Right.View)]
internal sealed class GetTransactionEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/transactions/{transactionId}");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!request.Route.TryGetValue("transactionId", out var raw) || !Guid.TryParse(raw, out var transactionId))
        {
            return EndpointResult.BadRequest(new { code = "Ledger.Transaction.Invalid", message = "A transaction id is required." });
        }

        var detail = await sender.Query(new GetTransactionQuery(transactionId), cancellationToken);
        return detail is null
            ? new EndpointResult { Status = 404, Body = new { code = "Ledger.Split.NotFound", message = "That transaction was not found." } }
            : EndpointResult.Ok(detail);
    }
}
