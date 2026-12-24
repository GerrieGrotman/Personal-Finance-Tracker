using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Categorisation.Application.Slices.ImportRules;

[RequiresRight(Right.EditCategory)]
internal sealed record ImportRuleItem(string Pattern, Guid? AccountingAccountId, string? CategoryName, string? MatchType, int? Priority);

[RequiresRight(Right.EditCategory)]
internal sealed record ImportRulesCommand(IReadOnlyList<ImportRuleItem> Rules) : ICommand<ImportRulesResult>;

internal sealed record ImportRulesResult(int ImportedCount, int SkippedCount);
