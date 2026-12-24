using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Ledger.Application.Slices.DownloadStatement;

namespace FinanceApp.Ledger.Adapters.Slices.DownloadStatement;

[RequiresRight(Right.View)]
internal sealed class DownloadStatementEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/statements/{statementId}/file");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!request.Route.TryGetValue("statementId", out var raw) || !Guid.TryParse(raw, out var statementId))
        {
            return EndpointResult.BadRequest(new { code = "Ledger.Statement.Invalid", message = "A statement id is required." });
        }

        try
        {
            var file = await sender.Query(new DownloadStatementQuery(statementId), cancellationToken);
            if (file is null)
            {
                return EndpointResult.NotFound(new { code = "Ledger.Statement.NotFound", message = "That statement was not found." });
            }

            if (file.Outcome != "ok" || file.Content is null)
            {
                return EndpointResult.NotFound(new { code = "Ledger.Statement.NoFile", message = "This statement has no stored file." });
            }

            return EndpointResult.File(file.Content, file.ContentType ?? "application/octet-stream", file.FileName ?? "statement.bin");
        }
        catch (InvalidOperationException ex)
        {
            return EndpointResult.BadRequest(new { code = "Ledger.Statement.StoreNotConfigured", message = ex.Message });
        }
    }
}
