using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Tests.Slices.ApproveRule;

public class ApproveRuleTests
{
    [Fact]
    public void Approving_a_learned_rule_lets_it_auto_apply()
    {
        var rule = MappingRule.Propose(new RuleId(Guid.NewGuid()), "Grocer", new CategoryId(Guid.NewGuid()), 1, RuleSource.Learned).Value;
        var next = rule.ApproveAsNewVersion(new RuleId(Guid.NewGuid()));
        Assert.True(next.IsSuccess);
        Assert.True(rule.Superseded);
        Assert.False(rule.AutoApplies);
        Assert.Equal(2, next.Value.Version);
        Assert.True(next.Value.AutoApplies);
    }
}
