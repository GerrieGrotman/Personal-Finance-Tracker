namespace FinanceApp.BuildingBlocks.Contracts;

public interface IIntegrationEvent
{
    Guid EventId { get; }

    DateTimeOffset OccurredUtc { get; }

    Guid CorrelationId { get; }
}
