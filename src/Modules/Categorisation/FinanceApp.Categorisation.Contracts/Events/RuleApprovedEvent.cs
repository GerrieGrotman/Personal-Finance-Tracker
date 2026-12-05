using FinanceApp.BuildingBlocks.Contracts;

namespace FinanceApp.Categorisation.Contracts.Events;

public sealed record RuleApprovedEvent(
    Guid EventId,
    DateTimeOffset OccurredUtc,
    Guid CorrelationId,
    Guid RuleId,
    Guid CategoryId,
    int Version) : IIntegrationEvent;
