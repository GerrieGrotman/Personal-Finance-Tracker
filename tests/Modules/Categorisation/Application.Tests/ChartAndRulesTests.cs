using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Application.Tests;

public class ChartAndRulesTests
{
    [Fact]
    public void Farm_improvements_stay_out_of_spending_and_apart_from_equipment()
    {
        var improvements = Category.Create(new CategoryId(Guid.NewGuid()), "Dam wall", group: ChartOfAccounts.FarmImprovements).Value;
        var equipment = Category.Create(new CategoryId(Guid.NewGuid()), "Tractor service", group: ChartOfAccounts.FarmEquipment).Value;
        Assert.True(improvements.CapitalGains);
        Assert.False(improvements.CountsInSpending);
        Assert.True(equipment.Farm);
        Assert.False(equipment.CapitalGains);
        Assert.True(equipment.CountsInSpending);
        Assert.Equal("capital-gain", improvements.Bucket);
        Assert.Equal("farm", equipment.Bucket);
    }

    [Fact]
    public void Home_improvements_are_capital_gains_and_stay_out_of_spending()
    {
        var home = Category.Create(new CategoryId(Guid.NewGuid()), "Roof repair", group: ChartOfAccounts.HomeImprovements).Value;
        Assert.True(home.CapitalGains);
        Assert.False(home.CountsInSpending);
        Assert.False(home.Farm);
        Assert.Equal("capital-gain", home.Bucket);
    }

    [Fact]
    public void Prefix_and_exact_rules_do_not_match_a_longer_substring()
    {
        var prefix = MappingRule.Propose(new RuleId(Guid.NewGuid()), "Corner", new CategoryId(Guid.NewGuid()), 10, RuleSource.Rule, matchMode: RuleMatchMode.Prefix).Value;
        var exact = MappingRule.Propose(new RuleId(Guid.NewGuid()), "Corner Grocer", new CategoryId(Guid.NewGuid()), 10, RuleSource.Rule, matchMode: RuleMatchMode.Exact).Value;
        Assert.True(prefix.Matches("Corner Grocer"));
        Assert.False(prefix.Matches("The Corner Grocer"));
        Assert.True(exact.Matches("Corner Grocer"));
        Assert.False(exact.Matches("Corner Grocer milk"));
    }

    [Fact]
    public void An_item_rule_is_tried_before_a_supplier_rule()
    {
        var groceries = Guid.NewGuid();
        var household = Guid.NewGuid();
        var supplier = MappingRule.Propose(new RuleId(Guid.NewGuid()), "Corner Grocer", new CategoryId(household), 50, RuleSource.Rule).Value;
        var item = MappingRule.Propose(new RuleId(Guid.NewGuid()), "milk", new CategoryId(groceries), 1, RuleSource.Rule, RuleLevel.Item).Value;
        var decision = RuleBook.Decide("Corner Grocer milk", [supplier, item], [], []);
        Assert.Equal(groceries, decision.Rule?.CategoryId.Value);
    }

    [Fact]
    public void Equal_rules_that_disagree_go_to_triage()
    {
        var left = MappingRule.Propose(new RuleId(Guid.NewGuid()), "Corner Grocer", new CategoryId(Guid.NewGuid()), 10, RuleSource.Rule).Value;
        var right = MappingRule.Propose(new RuleId(Guid.NewGuid()), "Corner Grocer", new CategoryId(Guid.NewGuid()), 10, RuleSource.Rule).Value;
        var decision = RuleBook.Decide("Corner Grocer", [left, right], [], []);
        Assert.Null(decision.Rule);
        Assert.Equal("conflict", decision.Reason);
    }

    [Fact]
    public void A_mixed_supplier_with_no_item_rule_goes_to_triage()
    {
        var rule = MappingRule.Propose(new RuleId(Guid.NewGuid()), "Hardware", new CategoryId(Guid.NewGuid()), 10, RuleSource.Rule).Value;
        var decision = RuleBook.Decide("Hardware", [rule], ["Hardware"], []);
        Assert.Null(decision.Rule);
        Assert.Equal("mixed", decision.Reason);
    }

    [Fact]
    public void An_item_sent_to_two_accounts_is_not_guessed()
    {
        var decision = RuleBook.Decide(
            "milk",
            [],
            [],
            [("milk", Guid.NewGuid()), ("milk", Guid.NewGuid())]);
        Assert.Null(decision.Rule);
        Assert.Equal("history", decision.Reason);
    }
}
