using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Categorisation.Application.Slices.ListCategories;

[RequiresRight(Right.View)]
internal sealed record ListCategoriesQuery : IQuery<IReadOnlyList<CategoryListItem>>
{
    public static readonly ListCategoriesQuery Instance = new();
}

internal sealed record CategoryListItem(Guid CategoryId, string Name, string Bucket);
