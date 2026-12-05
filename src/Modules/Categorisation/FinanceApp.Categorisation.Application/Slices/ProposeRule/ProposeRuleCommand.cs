using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Categorisation.Application.Slices.ProposeRule;

[RequiresRight(Right.EditCategory)]
internal sealed record ProposeRuleCommand(string Token, Guid CategoryId, int Priority, string Source) : ICommand<ProposeRuleResult>;

internal sealed record ProposeRuleResult(Guid RuleId);
