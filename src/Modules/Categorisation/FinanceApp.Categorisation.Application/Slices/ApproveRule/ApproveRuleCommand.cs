using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Categorisation.Application.Slices.ApproveRule;

[RequiresRight(Right.EditCategory)]
internal sealed record ApproveRuleCommand(Guid RuleId) : ICommand<ApproveRuleResult>;

internal sealed record ApproveRuleResult(Guid RuleId);
