using FinanceApp.BuildingBlocks.Contracts;

namespace FinanceApp.Ledger.Contracts.Events;

public sealed record RecordedTransaction(Guid TransactionId, Guid AccountId, string Description, decimal Amount);

public sealed record TransactionsRecordedEvent(
    Guid EventId,
    DateTimeOffset OccurredUtc,
    Guid CorrelationId,
    IReadOnlyList<RecordedTransaction> Transactions) : IIntegrationEvent;
