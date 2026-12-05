using System.Text.Json;
using FinanceApp.BuildingBlocks.Contracts;
using FinanceApp.Categorisation.Application.Ports;

namespace FinanceApp.Categorisation.Adapters.Persistence;

internal sealed class SqlCatalogueOutbox(CategorisationDbContext db) : ICatalogueOutbox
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
            Status = 0
        });
        return Task.CompletedTask;
    }
}
