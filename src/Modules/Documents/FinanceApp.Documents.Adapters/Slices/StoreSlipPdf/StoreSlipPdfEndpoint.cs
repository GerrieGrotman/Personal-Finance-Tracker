using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Documents.Application.Slices.StoreSlipPdf;

namespace FinanceApp.Documents.Adapters.Slices.StoreSlipPdf;

[RequiresRight(Right.Upload)]
internal sealed class StoreSlipPdfEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/slips/pdf");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out Body? body))
        {
            return EndpointResult.BadRequest(new { code = "Documents.Slip.Invalid", message = "A JSON body is required." });
        }

        var pages = (body.Pages ?? []).Select(page => new StoreSlipPdfPage(page.PageNumber, page.Role)).ToArray();
        var result = await sender.Send(new StoreSlipPdfCommand(body.SlipId, body.FileId, pages), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { slipId = result.Value.SlipId, fileId = result.Value.FileId })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record PageBody(int PageNumber, string Role);

    private sealed record Body(Guid SlipId, string FileId, IReadOnlyList<PageBody>? Pages);
}
