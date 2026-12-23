using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Documents.Application.Slices.MatchSlip;

namespace FinanceApp.Documents.Adapters.Slices.MatchSlip;

[RequiresRight(Right.ManageAccounts)]
internal sealed class MatchSlipEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/slips/match");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out Body? body))
        {
            return EndpointResult.BadRequest(new { code = "Documents.Slip.Invalid", message = "A JSON body is required." });
        }

        var result = await sender.Send(new MatchSlipCommand(body.SlipId, body.TransactionId), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { slipId = result.Value.SlipId, transactionId = result.Value.TransactionId })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record Body(Guid SlipId, Guid TransactionId);
}
