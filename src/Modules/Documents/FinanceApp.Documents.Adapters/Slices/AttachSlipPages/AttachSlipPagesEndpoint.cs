using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Documents.Application.Slices.AttachSlipPages;

namespace FinanceApp.Documents.Adapters.Slices.AttachSlipPages;

[RequiresRight(Right.Upload)]
internal sealed class AttachSlipPagesEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/slips/pages");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out Body? body))
        {
            return EndpointResult.BadRequest(new { code = "Documents.Slip.Invalid", message = "A JSON body is required." });
        }

        var pages = (body.Pages ?? []).Select(page => new AttachSlipPage(page.PageNumber, page.Role, page.FileHash)).ToArray();
        var result = await sender.Send(new AttachSlipPagesCommand(body.SlipId, body.FileId, pages), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { slipId = result.Value.SlipId, pages = result.Value.Pages, duplicate = result.Value.Duplicate })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record PageBody(int PageNumber, string Role, string? FileHash);

    private sealed record Body(Guid SlipId, string FileId, IReadOnlyList<PageBody>? Pages);
}
