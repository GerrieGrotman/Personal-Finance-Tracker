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
}

public interface IAccountAccessQueries
{
    /// <summary>1 = totals, 2 = transactions. Includes accounts the user owns, at level 2.</summary>
    Task<IReadOnlyDictionary<Guid, int>> ForUserAsync(Guid userId, CancellationToken cancellationToken);
}
