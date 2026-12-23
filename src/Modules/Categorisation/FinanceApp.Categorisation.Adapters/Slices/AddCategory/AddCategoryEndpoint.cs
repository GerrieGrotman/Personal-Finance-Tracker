using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Categorisation.Application.Slices.AddCategory;

namespace FinanceApp.Categorisation.Adapters.Slices.AddCategory;

[RequiresRight(Right.EditCategory)]
internal sealed class AddCategoryEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Post("/categories");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken)
    {
        if (!EndpointJson.TryRead(request.Body, out NameBody? body))
        {
            return EndpointResult.BadRequest(new { code = "Categorisation.Category.Invalid", message = "A JSON body is required." });
        }

        var result = await sender.Send(new AddCategoryCommand(body?.Name ?? "", body?.Bucket, body?.Group), cancellationToken);
        return result.IsSuccess
            ? EndpointResult.Created(new { categoryId = result.Value.CategoryId })
            : EndpointResult.BadRequest(new { code = result.Error.Code, message = result.Error.Message });
    }

    private sealed record NameBody(string Name, string? Bucket, string? Group);
}
