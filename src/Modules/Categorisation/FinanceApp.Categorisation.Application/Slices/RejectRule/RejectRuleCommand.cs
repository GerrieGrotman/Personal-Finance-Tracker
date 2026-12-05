using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Categorisation.Application.Slices.RejectRule;

[RequiresRight(Right.EditCategory)]
internal sealed record RejectRuleCommand(Guid RuleId) : ICommand<RejectRuleResult>;

internal sealed record RejectRuleResult(Guid RuleId);
