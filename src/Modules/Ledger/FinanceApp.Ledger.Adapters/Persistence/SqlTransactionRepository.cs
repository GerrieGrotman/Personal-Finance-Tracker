using FinanceApp.BuildingBlocks.Domain;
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
            Fingerprint = transaction.Fingerprint,
            CategoryId = transaction.CategoryId,
            Channel = transaction.Channel.ToString(),
            CardId = transaction.CardId,
            CardLast4 = transaction.CardLast4,
            Kind = transaction.Kind.ToString(),
            StaffPayment = transaction.StaffPayment,
            WorkNote = transaction.WorkNote
        });
        db.Allocations.Add(new AllocationRow
        {
            Id = Guid.NewGuid(),
            TransactionId = transaction.Id.Value,
            AccountId = transaction.CategoryId ?? Guid.Parse("00000000-0000-0000-0000-0000000000a1"),
            Amount = transaction.Amount.Amount,
            Source = "import"
        });
        return Task.CompletedTask;
    }

    public async Task<LedgerTransaction?> GetAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        var row = await db.Transactions.FirstOrDefaultAsync(item => item.Id == transactionId, cancellationToken);
        if (row is null)
        {
            return null;
        }

        Enum.TryParse<TimeSource>(row.TimeSource, out var source);
        return LedgerTransaction.Restore(
            new TransactionId(row.Id),
            new AccountId(row.AccountId),
            new UserId(row.OwnerId),
            row.Date,
            row.Time,
            source,
            row.Description,
            row.Amount,
            row.Balance,
            row.Fingerprint,
            row.CategoryId,
            Enum.TryParse<CardChannel>(row.Channel, out var channel) ? channel : CardChannel.Unknown,
            row.CardId,
            row.CardLast4,
            Enum.TryParse<TransactionKind>(row.Kind, out var kind) ? kind : TransactionKind.Other,
            row.StaffPayment,
            row.WorkNote);
    }

    public async Task SaveAsync(LedgerTransaction transaction, CancellationToken cancellationToken)
    {
        var row = await db.Transactions.FirstAsync(item => item.Id == transaction.Id.Value, cancellationToken);
        row.CategoryId = transaction.CategoryId;
        row.StaffPayment = transaction.StaffPayment;
        row.WorkNote = transaction.WorkNote;
        var lines = await db.Allocations.Where(item => item.TransactionId == transaction.Id.Value).ToListAsync(cancellationToken);
        if (lines.Count == 1 && transaction.CategoryId is Guid categoryId)
        {
            lines[0].AccountId = categoryId;
        }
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

internal sealed class SqlStatementRepository(LedgerDbContext db) : IStatementRepository
{
    public async Task<Guid> UpsertAsync(
        Guid id,
        Guid accountId,
        int? statementNumber,
        DateOnly closingDate,
        decimal? openingBalance,
        decimal closingBalance,
        StatementFileMeta? file,
        CancellationToken cancellationToken)
    {
        var row = statementNumber is int number
            ? await db.Statements.FirstOrDefaultAsync(item => item.AccountId == accountId && item.StatementNumber == number, cancellationToken)
            : await db.Statements.FirstOrDefaultAsync(item => item.AccountId == accountId && item.ClosingDate == closingDate && item.StatementNumber == null, cancellationToken);
        if (row is null)
        {
            db.Statements.Add(new StatementRow
            {
                Id = id,
                AccountId = accountId,
                StatementNumber = statementNumber,
                ClosingDate = closingDate,
                OpeningBalance = openingBalance,
                ClosingBalance = closingBalance,
                FileId = file?.FileId,
                FileName = file?.FileName,
                ContentType = file?.ContentType,
                ByteSize = file?.ByteSize,
                FileHash = file?.FileHash,
                StoredUtc = file?.StoredUtc,
                Provider = file?.Provider
            });
            return id;
        }

        row.ClosingDate = closingDate;
        row.OpeningBalance = openingBalance ?? row.OpeningBalance;
        row.ClosingBalance = closingBalance;
        if (file is not null)
        {
            row.FileId = file.FileId;
            row.FileName = file.FileName;
            row.ContentType = file.ContentType;
            row.ByteSize = file.ByteSize;
            row.FileHash = file.FileHash;
            row.StoredUtc = file.StoredUtc;
            row.Provider = file.Provider;
        }

        return row.Id;
    }

    public async Task<StatementFileMeta?> FindByHashAsync(string fileHash, CancellationToken cancellationToken)
    {
        var row = (await db.Statements.AsNoTracking()
            .Where(item => item.FileHash == fileHash && item.FileId != null)
            .ToListAsync(cancellationToken))
            .OrderBy(item => item.StoredUtc)
            .FirstOrDefault();
        return row is null || row.FileId is null || row.FileName is null || row.ContentType is null || row.FileHash is null || row.StoredUtc is null || row.Provider is null
            ? null
            : new StatementFileMeta(row.FileId, row.FileName, row.ContentType, row.ByteSize ?? 0, row.FileHash, row.StoredUtc.Value, row.Provider);
    }
}

internal sealed class SqlBalanceSnapshotRepository(LedgerDbContext db) : IBalanceSnapshotRepository
{
    public async Task UpsertAsync(Guid accountId, DateOnly date, decimal balance, SnapshotSource source, CancellationToken cancellationToken)
    {
        var row = await db.BalanceSnapshots.FirstOrDefaultAsync(item => item.AccountId == accountId && item.Date == date, cancellationToken);
        if (row is null)
        {
            db.BalanceSnapshots.Add(new BalanceSnapshotRow { AccountId = accountId, Date = date, Balance = balance, Source = source.ToString() });
            return;
        }

        if (row.Balance == balance && row.Source == source.ToString())
        {
            return;
        }

        row.Balance = balance;
        row.Source = source.ToString();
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
