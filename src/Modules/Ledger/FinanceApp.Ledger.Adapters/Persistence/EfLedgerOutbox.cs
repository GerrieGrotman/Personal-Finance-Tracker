using System.Text.Json;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Contracts;

namespace FinanceApp.Ledger.Adapters.Persistence;

internal sealed class EfLedgerOutbox(LedgerDbContext db) : IIntegrationEventOutbox
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public Task EnqueueAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        db.Outbox.Add(new OutboxRow
        {
            EventId = integrationEvent.EventId,
            CorrelationId = integrationEvent.CorrelationId,
            OccurredUtc = integrationEvent.OccurredUtc,
            Type = integrationEvent.GetType().FullName ?? integrationEvent.GetType().Name,
            Payload = JsonSerializer.Serialize(integrationEvent, integrationEvent.GetType(), Json),
            Status = 0,
            Attempts = 0,
            NextAttemptUtc = integrationEvent.OccurredUtc
        });
        return Task.CompletedTask;
    }
}
