using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Tests.Slices.ResolveTriage;

public class ResolveTriageTests
{
    [Fact]
    public void A_triage_choice_proposes_a_learned_rule_that_does_not_auto_apply()
    {
        var rule = MappingRule.Propose(new RuleId(Guid.NewGuid()), "Corner Grocer", new CategoryId(Guid.NewGuid()), 10, RuleSource.Learned).Value;
        Assert.False(rule.AutoApplies);
        Assert.Equal(RuleSource.Learned, rule.Source);
    }
}
