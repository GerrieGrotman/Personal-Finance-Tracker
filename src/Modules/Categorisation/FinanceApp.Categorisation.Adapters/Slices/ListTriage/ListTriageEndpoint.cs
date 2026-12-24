using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Categorisation.Application.Slices.ListTriage;

namespace FinanceApp.Categorisation.Adapters.Slices.ListTriage;

[RequiresRight(Right.EditCategory)]
internal sealed class ListTriageEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/triage");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return EndpointResult.Ok(await sender.Query(ListTriageQuery.Instance, cancellationToken));
        }
        catch (UnauthorizedAccessException ex)
        {
            return EndpointResult.Forbidden(new { code = "ListTriage.Forbidden", message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return EndpointResult.BadRequest(new { code = "ListTriage.Invalid", message = ex.Message });
        }
    }
}
