namespace FinanceApp.Ledger.Contracts;

public sealed record AllocationLine(Guid AccountId, decimal Amount, Guid? SlipLineId, decimal? Percentage = null, string? Note = null);

public interface IAllocationWriter
{
    Task AssignAsync(Guid transactionId, Guid accountId, CancellationToken cancellationToken);

    /// <summary>Returns an error message when the lines do not add up to the transaction amount.</summary>
    Task<string?> ReplaceAsync(Guid transactionId, IReadOnlyList<AllocationLine> lines, CancellationToken cancellationToken);

    Task<decimal?> AmountAsync(Guid transactionId, CancellationToken cancellationToken);
}
