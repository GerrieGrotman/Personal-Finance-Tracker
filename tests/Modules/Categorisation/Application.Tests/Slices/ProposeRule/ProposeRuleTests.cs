using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Tests.Slices.ProposeRule;

public class ProposeRuleTests
{
    [Fact]
    public void A_learned_rule_does_not_auto_apply()
    {
        var rule = MappingRule.Propose(new RuleId(Guid.NewGuid()), "Grocer", new CategoryId(Guid.NewGuid()), 1, RuleSource.Learned).Value;
        Assert.False(rule.AutoApplies);
        Assert.True(rule.Matches("CORNER GROCER"));
    }
}
