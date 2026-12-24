using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Documents.Application.Slices.ImportSlipReference;

namespace FinanceApp.Documents.Adapters.Slices.ImportSlipReference;

[RequiresRight(Right.Upload)]
internal sealed class ImportSlipReferenceEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/slips/references");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out Body? body) || body.Slips is null)
        {
            return EndpointResult.BadRequest(new { code = "Documents.Slip.Invalid", message = "A slips array is required." });
        }

        var slips = body.Slips.Select(slip => new ImportSlipItem(
            slip.Date,
            slip.Supplier ?? "",
            slip.Amount ?? 0,
            slip.Bucket,
            slip.CardLast4,
            slip.FileName,
            slip.Link,
            slip.ExternalPath,
            slip.Notes,
            slip.TransactionId)).ToArray();
        var result = await sender.Send(new ImportSlipReferenceCommand(slips), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { importedCount = result.Value.ImportedCount, skippedCount = result.Value.SkippedCount })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record SlipBody(DateOnly? Date, string? Supplier, decimal? Amount, string? Bucket, string? CardLast4, string? FileName, string? Link, string? ExternalPath, string? Notes, Guid? TransactionId);

    private sealed record Body(IReadOnlyList<SlipBody>? Slips);
}
