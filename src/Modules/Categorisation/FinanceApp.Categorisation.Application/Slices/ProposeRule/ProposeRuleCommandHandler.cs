using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Slices.ProposeRule;

internal sealed class ProposeRuleCommandHandler(ICatalogue catalogue, IIdGenerator ids) : ICommandHandler<ProposeRuleCommand, ProposeRuleResult>
{
    public async Task<Result<ProposeRuleResult>> Handle(ProposeRuleCommand command, CancellationToken cancellationToken)
    {
        var source = command.Source.Trim().ToLowerInvariant() switch
        {
            "me" => RuleSource.Me,
            "rule" => RuleSource.Rule,
            "manual" => RuleSource.Manual,
            "ai-suggested" => RuleSource.AiSuggested,
            _ => RuleSource.Learned
        };
        var rule = MappingRule.Propose(new RuleId(ids.NewGuid()), command.Token, new CategoryId(command.CategoryId), command.Priority, source);
        if (rule.IsFailure)
        {
            return rule.Error;
        }

        await catalogue.AddRuleAsync(rule.Value, cancellationToken);
        await catalogue.CommitAsync(cancellationToken);
        return new ProposeRuleResult(rule.Value.Id.Value);
    }
}
