using System.Text.Json;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Reporting.Application.Slices.ExportTransactions;

namespace FinanceApp.Reporting.Adapters.Slices.ExportTransactions;

[RequiresRight(Right.View)]
internal sealed class ExportTransactionsEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/exports/transactions");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        var body = JsonSerializer.Deserialize<ExportBody>(request.Body ?? "", new JsonSerializerOptions(JsonSerializerDefaults.Web));
        if (body is null)
        {
            return EndpointResult.BadRequest(new { code = "Reporting.Export.Invalid", message = "A period is required." });
        }

        var file = await sender.Query(new ExportTransactionsQuery(body.From, body.To, body.Text), cancellationToken);
        return EndpointResult.Ok(new { fileName = file.FileName, contentBase64 = Convert.ToBase64String(file.Content) });
    }

    private sealed record ExportBody(DateOnly From, DateOnly To, string? Text);
}
