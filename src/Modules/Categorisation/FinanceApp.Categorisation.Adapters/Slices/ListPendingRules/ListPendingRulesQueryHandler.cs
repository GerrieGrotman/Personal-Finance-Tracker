using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Application.Slices.ListPendingRules;
using FinanceApp.Categorisation.Domain.Rules;

namespace FinanceApp.Categorisation.Adapters.Slices.ListPendingRules;

internal sealed class ListPendingRulesQueryHandler(ICatalogue catalogue)
    : IScopedQueryHandler<ListPendingRulesQuery, IReadOnlyList<PendingRuleItem>>
{
    public async Task<IReadOnlyList<PendingRuleItem>> Handle(ListPendingRulesQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var pending = await catalogue.PendingAsync(cancellationToken);
        return pending.Select(rule => new PendingRuleItem(rule.Id.Value, rule.Token, rule.CategoryId.Value, rule.Priority, RuleMatchModes.Name(rule.MatchMode))).ToArray();
    }
}
