using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Application.Slices.GetTransaction;
using FinanceApp.Ledger.Contracts.Api;
using FinanceApp.Ledger.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Slices.GetTransaction;

internal sealed class GetTransactionQueryHandler(LedgerDbContext db)
    : IScopedQueryHandler<GetTransactionQuery, TransactionDetailDto?>
{
    public async Task<TransactionDetailDto?> Handle(GetTransactionQuery query, AccessScope scope, CancellationToken cancellationToken)
    {
        var visible = scope.ApplyCategories(
            scope.ApplyTo(
                db.Transactions.AsNoTracking().Where(row => row.Id == query.TransactionId),
                accountColumn: row => row.AccountId,
                ownerColumn: row => row.OwnerId,
                minimum: AccountAccessLevel.Transactions),
            row => row.CategoryId);
        var row = await visible.FirstOrDefaultAsync(cancellationToken);
        if (row is null)
        {
            return null;
        }

        var allocations = (await db.Allocations.AsNoTracking()
            .Where(item => item.TransactionId == row.Id)
            .ToListAsync(cancellationToken))
            .OrderByDescending(item => Math.Abs(item.Amount))
            .ToList();
        var remaining = Remaining(row.Amount, allocations);
        return new TransactionDetailDto(
            row.Id,
            row.AccountId,
            row.Date,
            row.Description,
            row.Amount,
            row.CategoryId,
            row.StaffPayment,
            row.WorkNote,
            decimal.Round(100m - remaining, 2, MidpointRounding.AwayFromZero),
            remaining,
            allocations.Select(item => new AllocationItemDto(item.AccountId, item.Amount, item.Percentage, item.Note)).ToArray());
    }

    private static decimal Remaining(decimal amount, IReadOnlyList<AllocationRow> allocations)
    {
        var unallocated = allocations.Where(item => item.AccountId == AllocationSplit.UnallocatedId).Sum(item => item.Amount);
        if (allocations.Count == 0)
        {
            return 100;
        }

        if (amount == 0)
        {
            return unallocated == 0 ? 0 : 100;
        }

        return decimal.Round(Math.Abs(unallocated) / Math.Abs(amount) * 100m, 2, MidpointRounding.AwayFromZero);
    }
}
