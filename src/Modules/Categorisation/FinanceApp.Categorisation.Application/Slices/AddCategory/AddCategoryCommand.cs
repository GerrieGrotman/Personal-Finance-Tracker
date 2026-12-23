using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Categorisation.Application.Slices.AddCategory;

[RequiresRight(Right.EditCategory)]
internal sealed record AddCategoryCommand(string Name, string? Bucket = null, string? Group = null) : ICommand<AddCategoryResult>;

internal sealed record AddCategoryResult(Guid CategoryId);
