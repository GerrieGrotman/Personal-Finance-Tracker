using FinanceApp.BuildingBlocks.Contracts;

namespace FinanceApp.Categorisation.Contracts.Events;

public sealed record ClassificationDecidedEvent(
    Guid EventId,
    DateTimeOffset OccurredUtc,
    Guid CorrelationId,
    Guid TransactionId,
    Guid CategoryId,
    int RuleVersion) : IIntegrationEvent;

public interface IClassificationDecidedHandler
{
    Task HandleAsync(ClassificationDecidedEvent integrationEvent, CancellationToken cancellationToken);
}
