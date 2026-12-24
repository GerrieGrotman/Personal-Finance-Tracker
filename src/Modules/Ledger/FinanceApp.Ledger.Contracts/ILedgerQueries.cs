using FinanceApp.Ledger.Contracts.Api;

namespace FinanceApp.Ledger.Contracts;

public interface ILedgerQueries
{
    Task<IReadOnlyList<TransactionExportRow>> ExportAsync(
        Guid userId,
        IReadOnlyDictionary<Guid, int> accountAccess,
        DateOnly from,
        DateOnly to,
        string? text,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ReportTransactionRow>> ReportTransactionsAsync(
        Guid userId,
        IReadOnlyDictionary<Guid, int> accountAccess,
        DateOnly from,
        DateOnly to,
        int minimumAccess,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ReportTransactionRow>>([]);

    /// <summary>
    /// Spending rows. A transaction with allocations is returned once per allocation, never also as the transaction amount.
    /// A transaction with no allocations is returned once, so totals stay the same before the backfill.
    /// </summary>
    Task<IReadOnlyList<ReportTransactionRow>> ReportSpendingRowsAsync(
        Guid userId,
        IReadOnlyDictionary<Guid, int> accountAccess,
        DateOnly from,
        DateOnly to,
        int minimumAccess,
        CancellationToken cancellationToken) =>
        ReportTransactionsAsync(userId, accountAccess, from, to, minimumAccess, cancellationToken);

    Task<ReportTransactionRow?> FindTransactionAsync(Guid transactionId, CancellationToken cancellationToken) =>
        Task.FromResult<ReportTransactionRow?>(null);

    Task<IReadOnlyList<AccountBalanceRow>> AccountBalancesAsync(
        Guid userId,
        IReadOnlyDictionary<Guid, int> accountAccess,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<AccountBalanceRow>>([]);
}

public sealed record ReportTransactionRow(
    Guid TransactionId,
    Guid AccountId,
    Guid OwnerId,
    string AccountName,
    DateOnly AccountOpened,
    DateOnly Date,
    string Description,
    decimal Amount,
    Guid? CategoryId,
    string Channel,
    Guid? CardId,
    string? CardLast4,
    string? CardLabel,
    string Kind,
    bool StaffPayment = false,
    string? WorkNote = null,
    string? Note = null,
    decimal? Percentage = null,
    decimal RemainingPercent = 0);

public sealed record SnapshotPoint(DateOnly Date, decimal Balance, string Source);

public sealed record AccountBalanceRow(
    Guid AccountId,
    Guid OwnerId,
    string DisplayName,
    DateOnly? Opened,
    decimal? OpeningBalance,
    IReadOnlyList<SnapshotPoint> Snapshots);

public interface IAccountAccessQueries
{
    /// <summary>1 = totals, 2 = transactions. Includes accounts the user owns, at level 2.</summary>
    Task<IReadOnlyDictionary<Guid, int>> ForUserAsync(Guid userId, CancellationToken cancellationToken);
}
