using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Reporting.Application.Slices.GetCgtProof;

namespace FinanceApp.Reporting.Adapters.Slices.GetCgtProof;

[RequiresRight(Right.View)]
internal sealed class GetCgtProofEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/reports/cgt-proof");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!request.Query.TryGetValue("taxYear", out var raw) || !int.TryParse(raw, out var taxYear))
        {
            return EndpointResult.BadRequest(new { code = "Reporting.Cgt.TaxYear", message = "A tax year is required." });
        }

        var include = request.Query.TryGetValue("includeWorkbookBase64", out var flag) && string.Equals(flag, "true", StringComparison.OrdinalIgnoreCase);
        try
        {
            return EndpointResult.Ok(await sender.Query(new GetCgtProofQuery(taxYear, include), cancellationToken));
        }
        catch (InvalidOperationException ex)
        {
            return EndpointResult.BadRequest(new { code = "GetCgtProof.Invalid", message = ex.Message });
        }
    }
}
