using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Identity.Application.Slices.DrainOutbox;

namespace FinanceApp.Identity.Adapters.Slices.DrainOutbox;

internal sealed class DrainOutboxEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/system/outbox/drain");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        var result = await sender.Send(DrainOutboxCommand.Instance, cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { drained = result.Value.Drained })
            : EndpointResult.Forbidden(new { code = result.Error.Code, message = result.Error.Message });
    }
}
