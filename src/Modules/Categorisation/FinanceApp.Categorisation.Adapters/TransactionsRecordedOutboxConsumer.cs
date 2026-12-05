using System.Text.Json;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Categorisation.Application.Slices.OnTransactionsRecorded;
using FinanceApp.Ledger.Contracts.Events;

namespace FinanceApp.Categorisation.Adapters;

internal sealed class TransactionsRecordedOutboxConsumer(OnTransactionsRecordedHandler handler) : IOutboxMessageHandler
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string EventType => typeof(TransactionsRecordedEvent).FullName!;

    public async Task HandleAsync(string payload, CancellationToken cancellationToken)
    {
        var integrationEvent = JsonSerializer.Deserialize<TransactionsRecordedEvent>(payload, Json);
        if (integrationEvent is not null)
        {
            await handler.Handle(integrationEvent, cancellationToken);
        }
    }
}
