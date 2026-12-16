using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Identity.Application.Slices.AddAllowListEntry;

namespace FinanceApp.Identity.Adapters.Slices.AddAllowListEntry;

[RequiresRight(Right.ManageAccounts)]
internal sealed class AddAllowListEntryEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/allow-list");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out Body? body))
        {
            return EndpointResult.BadRequest(new { code = "Identity.AllowList.Invalid", message = "A JSON body is required." });
        }

        var result = await sender.Send(new AddAllowListEntryCommand(body?.Subject ?? "", body?.Role ?? ""), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Created(new { entryId = result.Value.EntryId })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record Body(string Subject, string Role);
}
