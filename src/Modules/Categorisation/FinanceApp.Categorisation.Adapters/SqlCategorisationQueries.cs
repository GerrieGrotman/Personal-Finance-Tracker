using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Contracts;

namespace FinanceApp.Categorisation.Adapters;

internal sealed class SqlCategorisationQueries(ICatalogue catalogue) : ICategorisationQueries
{
    public async Task<IReadOnlyList<CategoryCatalogueItem>> ListAsync(CancellationToken cancellationToken)
    {
        var rows = await catalogue.ListCategoriesAsync(cancellationToken);
        return rows.Select(row => new CategoryCatalogueItem(row.Id, row.Name, row.Bucket, row.Group, row.Kind, row.CountsInSpending, row.Farm, row.CapitalGains, row.Tax)).ToArray();
    }
}
