using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Documents.Application.Slices.CaptureSlip;

namespace FinanceApp.Documents.Adapters.Slices.CaptureSlip;

[RequiresRight(Right.Upload)]
internal sealed class CaptureSlipEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/slips");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out Body? body))
        {
            return EndpointResult.BadRequest(new { code = "Documents.Slip.Invalid", message = "A JSON body is required." });
        }

        var lines = (body.Lines ?? []).Select(line => new CaptureSlipLine(line.Text, line.Amount)).ToArray();
        var pages = (body.Pages ?? []).Select(page => new CaptureSlipPage(page.PageNumber, page.Role)).ToArray();
        var result = await sender.Send(
            new CaptureSlipCommand(body.FileId, body.Supplier ?? "", body.CapturedOn, body.Kind ?? "slip", body.Cash, body.Total, body.Vat, body.Discount, body.Partial, lines, body.CardLast4, pages, body.PaymentAmount, body.PaymentLast4, body.FileHash),
            cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Created(new { slipId = result.Value.SlipId, lines = result.Value.Lines, duplicate = result.Value.Duplicate })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record LineBody(string Text, decimal Amount);

    private sealed record PageBody(int PageNumber, string Role);

    private sealed record Body(string FileId, string? Supplier, DateOnly? CapturedOn, string? Kind, bool Cash, decimal Total, decimal Vat, decimal Discount, bool Partial, IReadOnlyList<LineBody>? Lines, string? CardLast4, IReadOnlyList<PageBody>? Pages, decimal? PaymentAmount, string? PaymentLast4, string? FileHash);
}
