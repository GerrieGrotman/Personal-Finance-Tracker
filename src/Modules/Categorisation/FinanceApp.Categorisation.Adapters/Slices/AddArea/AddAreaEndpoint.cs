using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Categorisation.Application.Slices.AddArea;

namespace FinanceApp.Categorisation.Adapters.Slices.AddArea;

[RequiresRight(Right.EditCategory)]
internal sealed class AddAreaEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/areas");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out NameBody? body))
        {
            return EndpointResult.BadRequest(new { code = "Categorisation.Area.Invalid", message = "A JSON body is required." });
        }

        var result = await sender.Send(new AddAreaCommand(body?.Name ?? ""), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Created(new { areaId = result.Value.AreaId })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record NameBody(string Name);
}
