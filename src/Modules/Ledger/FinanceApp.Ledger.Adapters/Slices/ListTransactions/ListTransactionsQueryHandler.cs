using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Application.Slices.ListTransactions;
using FinanceApp.Ledger.Contracts.Api;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Slices.ListTransactions;

internal sealed class ListTransactionsQueryHandler(LedgerDbContext db)
    : IScopedQueryHandler<ListTransactionsQuery, IReadOnlyList<TransactionListItemDto>>
{
    public async Task<IReadOnlyList<TransactionListItemDto>> Handle(
        ListTransactionsQuery query,
        AccessScope scope,
        CancellationToken cancellationToken)
    {
        var rows = db.Transactions.AsNoTracking();
        var visible = scope.ApplyCategories(
            scope.ApplyTo(
                rows,
                accountColumn: row => row.AccountId,
                ownerColumn: row => row.OwnerId,
                minimum: AccountAccessLevel.Transactions),
            row => row.CategoryId);
        if (query.AccountId is { } accountId)
        {
            visible = visible.Where(row => row.AccountId == accountId);
        }

        if (query.From is { } from)
        {
            visible = visible.Where(row => row.Date >= from);
        }

        if (query.To is { } to)
        {
            visible = visible.Where(row => row.Date <= to);
        }

        if (!string.IsNullOrWhiteSpace(query.Text))
        {
            var text = query.Text.Trim();
            visible = visible.Where(row => row.Description.Contains(text));
        }

        return await visible.OrderByDescending(row => row.Date)
            .Select(row => new TransactionListItemDto(
                row.Id, row.AccountId, row.Date, row.Time, row.TimeSource, row.Description, row.Amount, row.Balance, row.OwnerId, row.CategoryId, row.StaffPayment, row.WorkNote, 100, 0))
            .ToListAsync(cancellationToken);
    }
}
