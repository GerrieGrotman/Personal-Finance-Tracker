using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Application.Ports;
using FinanceApp.Categorisation.Application.Slices.ListTriage;
using FinanceApp.Categorisation.Domain.Rules;
using FinanceApp.Documents.Contracts;
using FinanceApp.Ledger.Contracts;

namespace FinanceApp.Categorisation.Adapters.Slices.ListTriage;

internal sealed class ListTriageQueryHandler(ICatalogue catalogue, ILedgerQueries ledger, IDocumentsQueries slips)
    : IScopedQueryHandler<ListTriageQuery, IReadOnlyList<TriageItem>>
{
    public async Task<IReadOnlyList<TriageItem>> Handle(ListTriageQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var grants = scope.AccountGrants.ToDictionary(pair => pair.Key, pair => (int)pair.Value);
        var rows = await ledger.ReportTransactionsAsync(
            scope.UserId.Value,
            grants,
            new DateOnly(2000, 1, 1),
            new DateOnly(2100, 1, 1),
            (int)AccountAccessLevel.Transactions,
            cancellationToken);
        var visible = scope.ApplyCategories(
            scope.ApplyTo(rows.AsQueryable(), row => row.AccountId, row => row.OwnerId, AccountAccessLevel.Transactions),
            row => row.CategoryId).ToList();
        var rules = await catalogue.AutoRulesAsync(cancellationToken);
        var mixed = await catalogue.MixedSuppliersAsync(cancellationToken);
        var choices = await catalogue.ChoicesAsync(cancellationToken);
        var items = new List<TriageItem>();
        foreach (var row in visible)
        {
            var decision = RuleBook.Decide(row.Description, rules, mixed, choices);
            var unallocated = row.CategoryId is null || row.CategoryId == ChartOfAccounts.UnallocatedId;
            if (!unallocated && decision.Rule is not null)
            {
                continue;
            }

            var past = choices
                .Where(choice => row.Description.Contains(choice.Token, StringComparison.OrdinalIgnoreCase))
                .GroupBy(choice => choice.AccountId)
                .Select(group => new PastChoice(group.Key, group.Count()))
                .ToArray();
            items.Add(new TriageItem(row.TransactionId, row.Date, row.Description, row.Amount, unallocated && decision.Rule is not null ? "unallocated" : decision.Reason, past));
        }

        foreach (var line in await slips.RemaindersAsync(scope.UserId.Value, cancellationToken))
        {
            items.Add(new TriageItem(line.LineId, line.Date, line.Text, line.Amount, "remainder", [], line.SlipId, line.LineId));
        }

        return items;
    }
}
