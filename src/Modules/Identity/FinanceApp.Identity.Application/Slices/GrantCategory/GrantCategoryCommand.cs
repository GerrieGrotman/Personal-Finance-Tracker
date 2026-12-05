using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Identity.Application.Slices.GrantCategory;

[RequiresRight(Right.ManageAccounts)]
internal sealed record GrantCategoryCommand(string Subject, Guid CategoryId) : ICommand<GrantCategoryResult>;

internal sealed record GrantCategoryResult(string Subject, Guid CategoryId);
