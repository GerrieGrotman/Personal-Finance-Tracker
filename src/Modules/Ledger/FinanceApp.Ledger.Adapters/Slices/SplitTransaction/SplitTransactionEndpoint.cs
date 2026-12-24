using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Application.Slices.SplitTransaction;
using FinanceApp.Ledger.Contracts;

namespace FinanceApp.Ledger.Adapters.Slices.SplitTransaction;

[RequiresRight(Right.ManageAccounts)]
internal sealed class SplitTransactionEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/transactions/split");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out Body? body))
        {
            return EndpointResult.BadRequest(new { code = "Ledger.Split.Invalid", message = "A JSON body is required." });
        }

        var lines = (body.Lines ?? []).Select(line => new AllocationLine(line.ChartId, line.Amount, null, line.Percentage, line.Note)).ToArray();
        var result = await sender.Send(new SplitTransactionCommand(body.TransactionId, lines, body.StaffPayment, body.WorkNote), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { transactionId = result.Value.TransactionId, lines = result.Value.Lines })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record LineBody(Guid ChartId, decimal Amount, decimal? Percentage = null, string? Note = null);

    private sealed record Body(Guid TransactionId, IReadOnlyList<LineBody>? Lines, bool StaffPayment = false, string? WorkNote = null);
}
