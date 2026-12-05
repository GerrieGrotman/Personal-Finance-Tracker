using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Categorisation.Application.Slices.DryRunRule;

[RequiresRight(Right.View)]
internal sealed record DryRunRuleQuery(Guid RuleId, DateOnly From, DateOnly To) : IQuery<DryRunRuleResult>;

internal sealed record DryRunRuleResult(int Version, IReadOnlyList<string> Descriptions);
