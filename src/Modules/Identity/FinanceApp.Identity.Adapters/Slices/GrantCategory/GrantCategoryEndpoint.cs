using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Identity.Application.Slices.GrantCategory;

namespace FinanceApp.Identity.Adapters.Slices.GrantCategory;

[RequiresRight(Right.ManageAccounts)]
internal sealed class GrantCategoryEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/category-grants");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out Body? body))
        {
            return EndpointResult.BadRequest(new { code = "Identity.Grant.Invalid", message = "A JSON body is required." });
        }

        var result = await sender.Send(new GrantCategoryCommand(body?.Subject ?? "", body?.CategoryId ?? Guid.Empty), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Ok(new { subject = result.Value.Subject, categoryId = result.Value.CategoryId })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record Body(string Subject, Guid CategoryId);
}
