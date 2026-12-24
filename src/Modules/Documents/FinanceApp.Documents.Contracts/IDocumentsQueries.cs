namespace FinanceApp.Documents.Contracts;

public sealed record CashSlipLine(Guid SlipId, Guid LineId, Guid OwnerId, DateOnly Date, string Text, decimal Amount, Guid? ChartId);

public sealed record RemainderSlipLine(Guid SlipId, Guid LineId, DateOnly Date, string Text, decimal Amount);

public sealed record SlipReferenceRow(
    Guid SlipId,
    Guid OwnerId,
    DateOnly Date,
    string? FileName,
    string? Link,
    string? ExternalPath,
    string? Bucket,
    Guid? TransactionId);

public interface IDocumentsQueries
{
    Task<IReadOnlyList<CashSlipLine>> CashLinesAsync(Guid ownerId, DateOnly from, DateOnly to, CancellationToken cancellationToken);

    Task<IReadOnlyList<RemainderSlipLine>> RemaindersAsync(Guid ownerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<SlipReferenceRow>> ReferencesAsync(Guid ownerId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SlipReferenceRow>>([]);
}
