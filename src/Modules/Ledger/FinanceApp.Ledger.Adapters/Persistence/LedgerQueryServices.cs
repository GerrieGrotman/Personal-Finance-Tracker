using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Persistence;

internal sealed class EfLedgerQueries(LedgerDbContext db) : ILedgerQueries
{
    public async Task<IReadOnlyList<TransactionExportRow>> ExportAsync(
        Guid userId,
        IReadOnlyDictionary<Guid, int> accountAccess,
        DateOnly from,
        DateOnly to,
        string? text,
        CancellationToken cancellationToken)
    {
        var grants = accountAccess.ToDictionary(pair => pair.Key, pair => (AccountAccessLevel)pair.Value);
        var scope = AccessScope.Create(new UserId(userId), false, [Right.View], null, grants);
        var rows = db.Transactions.AsNoTracking().Where(row => row.Date >= from && row.Date <= to);
        var visible = scope.ApplyCategories(
            scope.ApplyTo(rows, accountColumn: row => row.AccountId, ownerColumn: row => row.OwnerId, minimum: AccountAccessLevel.Transactions),
            row => row.CategoryId);
        if (!string.IsNullOrWhiteSpace(text))
        {
            var term = text.Trim();
            visible = visible.Where(row => row.Description.Contains(term));
        }

        return await visible.OrderBy(row => row.Date)
            .Select(row => new TransactionExportRow(row.Id, row.AccountId, row.OwnerId, row.Date, row.Time, row.TimeSource, row.Description, row.Amount, row.Balance, row.CategoryId))
            .ToListAsync(cancellationToken);
    }
}

internal sealed class EfAccountAccessQueries(LedgerDbContext db) : IAccountAccessQueries
{
    public async Task<IReadOnlyDictionary<Guid, int>> ForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var owned = await db.Accounts.AsNoTracking().Where(row => row.OwnerId == userId).Select(row => row.Id).ToListAsync(cancellationToken);
        var shared = await db.AccountShares.AsNoTracking().Where(row => row.GranteeUserId == userId).ToListAsync(cancellationToken);
        var result = owned.ToDictionary(id => id, _ => 2);
        foreach (var share in shared)
        {
            result[share.AccountId] = share.Level;
        }

        return result;
    }
}
