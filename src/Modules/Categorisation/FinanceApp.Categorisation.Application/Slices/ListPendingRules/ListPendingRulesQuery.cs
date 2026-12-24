using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Categorisation.Application.Slices.ListPendingRules;

[RequiresRight(Right.View)]
internal sealed record ListPendingRulesQuery : IQuery<IReadOnlyList<PendingRuleItem>>
{
    public static readonly ListPendingRulesQuery Instance = new();
}

internal sealed record PendingRuleItem(Guid RuleId, string Token, Guid CategoryId, int Priority, string MatchMode);
