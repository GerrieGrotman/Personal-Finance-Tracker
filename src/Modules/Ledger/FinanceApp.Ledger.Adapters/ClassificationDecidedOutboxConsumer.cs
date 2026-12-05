using System.Text.Json;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Categorisation.Contracts.Events;

namespace FinanceApp.Ledger.Adapters;

internal sealed class ClassificationDecidedOutboxConsumer(IClassificationDecidedHandler handler) : IOutboxMessageHandler
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string EventType => typeof(ClassificationDecidedEvent).FullName!;

    public async Task HandleAsync(string payload, CancellationToken cancellationToken)
    {
        var integrationEvent = JsonSerializer.Deserialize<ClassificationDecidedEvent>(payload, Json);
        if (integrationEvent is not null)
        {
            await handler.HandleAsync(integrationEvent, cancellationToken);
        }
    }
}
