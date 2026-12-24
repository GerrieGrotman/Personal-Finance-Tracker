using FinanceApp.Ledger.Domain.Transactions;

namespace FinanceApp.Ledger.Application.Ports;

internal interface ITransactionRepository
{
    Task AddAsync(LedgerTransaction transaction, CancellationToken cancellationToken);

    Task<LedgerTransaction?> GetAsync(Guid transactionId, CancellationToken cancellationToken);

    Task SaveAsync(LedgerTransaction transaction, CancellationToken cancellationToken);

    Task<HashSet<string>> ExistingFingerprintsAsync(Guid accountId, IReadOnlyCollection<string> fingerprints, CancellationToken cancellationToken);
}

internal interface IBalanceSnapshotRepository
{
    Task UpsertAsync(Guid accountId, DateOnly date, decimal balance, SnapshotSource source, CancellationToken cancellationToken);
}

internal sealed record StatementFileMeta(
    string FileId,
    string FileName,
    string ContentType,
    long ByteSize,
    string FileHash,
    DateTimeOffset StoredUtc,
    string Provider);

internal interface IStatementRepository
{
    Task<Guid> UpsertAsync(
        Guid id,
        Guid accountId,
        int? statementNumber,
        DateOnly closingDate,
        decimal? openingBalance,
        decimal closingBalance,
        StatementFileMeta? file,
        CancellationToken cancellationToken);

    Task<StatementFileMeta?> FindByHashAsync(string fileHash, CancellationToken cancellationToken);
}

internal interface IAccountShareRepository
{
    Task SaveAsync(Guid accountId, Guid granteeUserId, int level, CancellationToken cancellationToken);
}
