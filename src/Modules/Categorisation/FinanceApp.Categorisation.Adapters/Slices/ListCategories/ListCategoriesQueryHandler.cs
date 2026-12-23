using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Application.Slices.ListCategories;

namespace FinanceApp.Categorisation.Adapters.Slices.ListCategories;

internal sealed class ListCategoriesQueryHandler(ICatalogue catalogue)
    : IScopedQueryHandler<ListCategoriesQuery, IReadOnlyList<CategoryListItem>>
{
    public async Task<IReadOnlyList<CategoryListItem>> Handle(ListCategoriesQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var rows = await catalogue.ListCategoriesAsync(cancellationToken);
        return rows.Select(row => new CategoryListItem(row.Id, row.Name, row.Bucket, row.Group, row.Kind, row.CountsInSpending, row.Farm, row.CapitalGains, row.Tax)).ToArray();
    }
}
