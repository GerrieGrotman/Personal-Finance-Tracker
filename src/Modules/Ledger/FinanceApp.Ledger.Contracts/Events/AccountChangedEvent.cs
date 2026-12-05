using FinanceApp.BuildingBlocks.Contracts;

namespace FinanceApp.Ledger.Contracts.Events;

public sealed record AccountChangedEvent(
    Guid EventId,
    DateTimeOffset OccurredUtc,
    Guid CorrelationId,
    Guid AccountId,
    Guid OwnerId,
    string DisplayName) : IIntegrationEvent;
