using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Categorisation.Application.Slices.MarkMixedSupplier;

namespace FinanceApp.Categorisation.Adapters.Slices.MarkMixedSupplier;

[RequiresRight(Right.EditCategory)]
internal sealed class MarkMixedSupplierEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/suppliers/mixed");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out Body? body))
        {
            return EndpointResult.BadRequest(new { code = "Categorisation.Supplier.Invalid", message = "A JSON body is required." });
        }

        var result = await sender.Send(new MarkMixedSupplierCommand(body.Token), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { token = result.Value.Token })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record Body(string Token);
}
