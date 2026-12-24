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
        var scope = AccessScope.Create(new UserId(userId), false, [Right.View], null, grants, seesAllCategories: true);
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

    public async Task<IReadOnlyList<ReportTransactionRow>> ReportTransactionsAsync(
        Guid userId,
        IReadOnlyDictionary<Guid, int> accountAccess,
        DateOnly from,
        DateOnly to,
        int minimumAccess,
        CancellationToken cancellationToken)
    {
        var scope = Scope(userId, accountAccess);
        var level = (AccountAccessLevel)minimumAccess;
        var filtered = scope.ApplyCategories(
            scope.ApplyTo(
                db.Transactions.AsNoTracking().Where(row => row.Date >= from && row.Date <= to),
                row => row.AccountId,
                row => row.OwnerId,
                level),
            row => row.CategoryId);
        var rows = await filtered.ToListAsync(cancellationToken);
        var accounts = await db.Accounts.AsNoTracking().ToDictionaryAsync(account => account.Id, cancellationToken);
        var cards = await db.Cards.AsNoTracking().ToDictionaryAsync(card => card.Id, cancellationToken);
        var mapped = rows.Select(row =>
        {
            accounts.TryGetValue(row.AccountId, out var account);
            CardRow? card = null;
            if (row.CardId is Guid cardId)
            {
                cards.TryGetValue(cardId, out card);
            }

            return new ReportTransactionRow(
                row.Id,
                row.AccountId,
                row.OwnerId,
                account?.DisplayName ?? "",
                account?.OpeningDate ?? row.Date,
                row.Date,
                row.Description,
                row.Amount,
                row.CategoryId,
                row.Channel,
                row.CardId,
                row.CardLast4 ?? card?.Last4,
                card?.Label,
                row.Kind,
                row.StaffPayment,
                row.WorkNote);
        }).ToArray();
        var ids = mapped.Select(item => item.TransactionId).ToHashSet();
        var allocations = ids.Count == 0
            ? []
            : (await db.Allocations.AsNoTracking().ToListAsync(cancellationToken))
                .Where(item => ids.Contains(item.TransactionId))
                .ToList();
        var remaining = allocations
            .GroupBy(item => item.TransactionId)
            .ToDictionary(group => group.Key, group => Remaining(mapped.First(item => item.TransactionId == group.Key).Amount, group));
        return mapped.Select(item => item with
        {
            RemainingPercent = remaining.GetValueOrDefault(
                item.TransactionId,
                item.CategoryId is null || item.CategoryId == Guid.Parse("00000000-0000-0000-0000-0000000000a1") ? 100 : 0)
        }).ToArray();
    }

    private static decimal Remaining(decimal amount, IEnumerable<AllocationRow> allocations)
    {
        var unallocated = allocations.Where(item => item.AccountId == Guid.Parse("00000000-0000-0000-0000-0000000000a1")).Sum(item => item.Amount);
        if (amount == 0)
        {
            return unallocated == 0 ? 0 : 100;
        }

        return decimal.Round(Math.Abs(unallocated) / Math.Abs(amount) * 100m, 2, MidpointRounding.AwayFromZero);
    }

    public async Task<ReportTransactionRow?> FindTransactionAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        var row = await db.Transactions.AsNoTracking().FirstOrDefaultAsync(item => item.Id == transactionId, cancellationToken);
        if (row is null)
        {
            return null;
        }

        var account = await db.Accounts.AsNoTracking().FirstOrDefaultAsync(item => item.Id == row.AccountId, cancellationToken);
        return new ReportTransactionRow(
            row.Id,
            row.AccountId,
            row.OwnerId,
            account?.DisplayName ?? "",
            account?.OpeningDate ?? row.Date,
            row.Date,
            row.Description,
            row.Amount,
            row.CategoryId,
            row.Channel,
            row.CardId,
            row.CardLast4,
            null,
            row.Kind);
    }

    public async Task<IReadOnlyList<ReportTransactionRow>> ReportSpendingRowsAsync(
        Guid userId,
        IReadOnlyDictionary<Guid, int> accountAccess,
        DateOnly from,
        DateOnly to,
        int minimumAccess,
        CancellationToken cancellationToken)
    {
        var transactions = await ReportTransactionsAsync(userId, accountAccess, from, to, minimumAccess, cancellationToken);
        var ids = transactions.Select(row => row.TransactionId).ToArray();
        var idSet = ids.ToHashSet();
        var allocations = idSet.Count == 0
            ? []
            : (await db.Allocations.AsNoTracking().ToListAsync(cancellationToken))
                .Where(row => idSet.Contains(row.TransactionId))
                .ToList();
        var byTransaction = allocations.GroupBy(row => row.TransactionId).ToDictionary(group => group.Key, group => group.ToArray());
        var rows = new List<ReportTransactionRow>();
        foreach (var transaction in transactions)
        {
            if (!byTransaction.TryGetValue(transaction.TransactionId, out var lines) || lines.Length == 0)
            {
                rows.Add(transaction);
                continue;
            }

            foreach (var line in lines)
            {
                rows.Add(transaction with { Amount = line.Amount, CategoryId = line.AccountId, Note = line.Note, Percentage = line.Percentage });
            }
        }

        return rows;
    }

    public async Task<IReadOnlyList<AccountBalanceRow>> AccountBalancesAsync(
        Guid userId,
        IReadOnlyDictionary<Guid, int> accountAccess,
        CancellationToken cancellationToken)
    {
        var scope = Scope(userId, accountAccess);
        var accounts = await scope.ApplyTo(
                db.Accounts.AsNoTracking(),
                account => account.Id,
                account => account.OwnerId,
                AccountAccessLevel.Totals)
            .ToListAsync(cancellationToken);
        var ids = accounts.Select(account => account.Id).ToArray();
        var idSet = ids.ToHashSet();
        var snapshots = (await db.BalanceSnapshots.AsNoTracking().ToListAsync(cancellationToken))
            .Where(row => idSet.Contains(row.AccountId))
            .ToList();
        return accounts.Select(account => new AccountBalanceRow(
            account.Id,
            account.OwnerId,
            account.DisplayName,
            account.OpeningDate,
            account.OpeningBalance,
            snapshots.Where(row => row.AccountId == account.Id)
                .Select(row => new SnapshotPoint(row.Date, row.Balance, row.Source))
                .ToArray())).ToArray();
    }

    private static AccessScope Scope(Guid userId, IReadOnlyDictionary<Guid, int> accountAccess)
    {
        var grants = accountAccess.ToDictionary(pair => pair.Key, pair => (AccountAccessLevel)pair.Value);
        // Callers apply category scope. This query only enforces account access.
        return AccessScope.Create(new UserId(userId), false, [Right.View], null, grants, seesAllCategories: true);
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
