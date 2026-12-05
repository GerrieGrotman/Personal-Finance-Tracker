using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Tests.Slices.RejectRule;

public class RejectRuleTests
{
    [Fact]
    public void Rejecting_a_learned_rule_keeps_it_from_auto_applying()
    {
        var rule = MappingRule.Propose(new RuleId(Guid.NewGuid()), "Grocer", new CategoryId(Guid.NewGuid()), 1, RuleSource.Learned).Value;
        Assert.True(rule.Reject().IsSuccess);
        Assert.True(rule.Superseded);
        Assert.False(rule.AutoApplies);
        Assert.Equal(1, rule.Version);
    }
}
