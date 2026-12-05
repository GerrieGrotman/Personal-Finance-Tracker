using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Domain.Transactions;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Persistence;

internal sealed class SqlTransactionRepository(LedgerDbContext db) : ITransactionRepository
{
    public Task AddAsync(LedgerTransaction transaction, CancellationToken cancellationToken)
    {
        db.Transactions.Add(new TransactionRow
        {
            Id = transaction.Id.Value,
            AccountId = transaction.AccountId.Value,
            OwnerId = transaction.OwnerId.Value,
            Date = transaction.Moment.Date,
            Time = transaction.Moment.Time,
            TimeSource = transaction.Moment.Source.ToString(),
            Description = transaction.Description,
            Amount = transaction.Amount.Amount,
            Balance = transaction.Balance.Amount,
            Fingerprint = transaction.Fingerprint
        });
        return Task.CompletedTask;
    }

    public async Task<HashSet<string>> ExistingFingerprintsAsync(Guid accountId, IReadOnlyCollection<string> fingerprints, CancellationToken cancellationToken)
    {
        var found = await db.Transactions.AsNoTracking()
            .Where(row => row.AccountId == accountId && fingerprints.Contains(row.Fingerprint))
            .Select(row => row.Fingerprint)
            .ToListAsync(cancellationToken);
        return found.ToHashSet(StringComparer.Ordinal);
    }
}

internal sealed class SqlAccountShareRepository(LedgerDbContext db) : IAccountShareRepository
{
    public async Task SaveAsync(Guid accountId, Guid granteeUserId, int level, CancellationToken cancellationToken)
    {
        var row = await db.AccountShares.FirstOrDefaultAsync(
            share => share.AccountId == accountId && share.GranteeUserId == granteeUserId,
            cancellationToken);
        if (row is null)
        {
            db.AccountShares.Add(new AccountShareRow { AccountId = accountId, GranteeUserId = granteeUserId, Level = level });
            return;
        }

        row.Level = level;
    }
}
