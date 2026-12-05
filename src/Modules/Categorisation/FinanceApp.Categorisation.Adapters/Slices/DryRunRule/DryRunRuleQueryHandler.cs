using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Application.Slices.DryRunRule;
using FinanceApp.Categorisation.Domain.Rules;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.Categorisation.Adapters.Slices.DryRunRule;

internal sealed class DryRunRuleQueryHandler(ICatalogue catalogue, ILedgerQueries ledger)
    : IScopedQueryHandler<DryRunRuleQuery, DryRunRuleResult>
{
    public async Task<DryRunRuleResult> Handle(DryRunRuleQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var rule = await catalogue.GetRuleAsync(new RuleId(query.RuleId), cancellationToken);
        if (rule is null)
        {
            return new DryRunRuleResult(0, []);
        }

        var grants = scope.AccountGrants.ToDictionary(pair => pair.Key, pair => (int)pair.Value);
        var rows = await ledger.ExportAsync(scope.UserId.Value, grants, query.From, query.To, null, cancellationToken);
        var visible = scope.ApplyCategories(
            scope.ApplyTo(
                rows.AsQueryable(),
                accountColumn: row => row.AccountId,
                ownerColumn: row => row.OwnerId,
                minimum: AccountAccessLevel.Transactions),
            row => row.CategoryId);
        var hits = visible.Where(row => rule.Matches(row.Description)).Select(row => row.Description).ToArray();
        return new DryRunRuleResult(rule.Version, hits);
    }
}
