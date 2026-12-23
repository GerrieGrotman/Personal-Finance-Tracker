using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Documents.Application.Slices.AllocateSlipLine;

namespace FinanceApp.Documents.Adapters.Slices.AllocateSlipLine;

[RequiresRight(Right.EditCategory)]
internal sealed class AllocateSlipLineEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/slips/lines");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out Body? body))
        {
            return EndpointResult.BadRequest(new { code = "Documents.Slip.Invalid", message = "A JSON body is required." });
        }

        var result = await sender.Send(new AllocateSlipLineCommand(body.SlipId, body.LineId, body.ChartId), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { lineId = result.Value.LineId, chartId = result.Value.ChartId })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record Body(Guid SlipId, Guid LineId, Guid ChartId);
}
