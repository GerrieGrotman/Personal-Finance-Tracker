using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Application.Slices.ListAreas;

namespace FinanceApp.Categorisation.Adapters.Slices.ListAreas;

internal sealed class ListAreasQueryHandler(ICatalogue catalogue)
    : IScopedQueryHandler<ListAreasQuery, IReadOnlyList<AreaListItem>>
{
    public async Task<IReadOnlyList<AreaListItem>> Handle(ListAreasQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var rows = await catalogue.ListAreasAsync(cancellationToken);
        return rows.Select(row => new AreaListItem(row.Id, row.Name)).ToArray();
    }
}
