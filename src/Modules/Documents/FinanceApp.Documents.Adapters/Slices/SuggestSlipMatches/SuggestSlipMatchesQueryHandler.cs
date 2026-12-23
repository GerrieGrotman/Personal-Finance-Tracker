using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Documents.Application.Ports;
using FinanceApp.Documents.Application.Slices.SuggestSlipMatches;
using FinanceApp.Documents.Domain.Slips;
using FinanceApp.Ledger.Contracts;

namespace FinanceApp.Documents.Adapters.Slices.SuggestSlipMatches;

internal sealed class SuggestSlipMatchesQueryHandler(ISlipStore slips, ILedgerQueries ledger)
    : IScopedQueryHandler<SuggestSlipMatchesQuery, SuggestSlipMatchesResult>
{
    public async Task<SuggestSlipMatchesResult> Handle(SuggestSlipMatchesQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var slip = await slips.ReadMatchSourceAsync(query.SlipId, cancellationToken);
        if (slip is null || slip.OwnerId != scope.UserId.Value || slip.Linked || slip.Cash)
        {
            return new SuggestSlipMatchesResult(false, false, []);
        }

        var grants = scope.AccountGrants.ToDictionary(pair => pair.Key, pair => (int)pair.Value);
        var from = slip.CapturedOn.AddDays(-SlipMatch.DateWindowDays);
        var to = slip.CapturedOn.AddDays(SlipMatch.DateWindowDays);
        var rows = await ledger.ReportTransactionsAsync(
            scope.UserId.Value,
            grants,
            from,
            to,
            (int)AccountAccessLevel.Transactions,
            cancellationToken);
        var visible = scope.ApplyCategories(
            scope.ApplyTo(rows.AsQueryable(), row => row.AccountId, row => row.OwnerId, AccountAccessLevel.Transactions),
            row => row.CategoryId);
        var candidates = SlipMatch.Suggest(
            slip.Total,
            slip.CapturedOn,
            slip.Supplier,
            slip.CardLast4,
            visible.Select(row => new SlipMatchRow(row.TransactionId, row.Date, row.Description, row.Amount, row.CardLast4)));
        return new SuggestSlipMatchesResult(
            SlipMatch.Ambiguous(candidates),
            false,
            candidates.Select(item => new SuggestSlipMatchesItem(item.TransactionId, item.Date, item.Description, item.Amount, item.CardLast4, item.Score)).ToArray());
    }
}
