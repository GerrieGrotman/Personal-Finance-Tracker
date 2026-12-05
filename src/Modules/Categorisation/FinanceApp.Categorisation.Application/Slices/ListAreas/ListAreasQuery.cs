using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Categorisation.Application.Slices.ListAreas;

[RequiresRight(Right.View)]
internal sealed record ListAreasQuery : IQuery<IReadOnlyList<AreaListItem>>
{
    public static readonly ListAreasQuery Instance = new();
}

internal sealed record AreaListItem(Guid AreaId, string Name);
