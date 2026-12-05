using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.ModuleToken.Application.Slices.SliceToken;

namespace FinanceApp.ModuleToken.Adapters.Slices.SliceToken;

[RequiresRight(Right.EditCategory)]
internal sealed class SliceTokenEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/module-token/slice-token");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new SliceTokenCommand(request.Body ?? ""), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { id = result.Value.Id })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }
}
