using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Application.Slices.ImportStatement;
using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.Ledger.Adapters.Slices.ImportStatement;

[RequiresRight(Right.Upload)]
internal sealed class ImportStatementEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/statements");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out ImportStatementRequest? body))
        {
            return EndpointResult.BadRequest(new { code = "Ledger.Transaction.Invalid", message = "A body is required." });
        }

        var command = new ImportStatementCommand(
            body.AccountId,
            body.Transactions.Select(row => new ImportRow(row.Date, row.Time, row.TimeSource, row.Description, row.Amount, row.Balance, row.CardLast4, row.Channel, row.Kind)).ToArray(),
            body.ClosingDate,
            body.ClosingBalance,
            body.StatementNumber,
            body.OpeningBalance,
            body.FileName,
            body.ContentType,
            body.ContentBase64);
        var result = await sender.Send(command, cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new ImportStatementResponse(result.Value.Added, result.Value.AlreadyThere))
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }
}
