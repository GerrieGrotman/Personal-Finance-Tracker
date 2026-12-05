using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Categorisation.Application.Slices.ListCategories;

namespace FinanceApp.Categorisation.Adapters.Slices.ListCategories;

[RequiresRight(Right.View)]
internal sealed class ListCategoriesEndpoint(ISender sender) : IEndpoint
{
    public EndpointRoute Route => EndpointRoute.Get("/categories");

    public async Task<EndpointResult> Handle(EndpointRequest request, CancellationToken cancellationToken) =>
        EndpointResult.Ok(await sender.Query(ListCategoriesQuery.Instance, cancellationToken));
}
