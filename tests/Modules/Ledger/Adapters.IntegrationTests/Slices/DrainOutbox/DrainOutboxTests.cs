using System.Text.Json;
using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Categorisation.Contracts.Events;
using FinanceApp.Ledger.Adapters.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Ledger.Adapters.IntegrationTests.Slices.DrainOutbox;

public sealed class DrainOutboxTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _services;
    private readonly RecordingHandler _handler = new();

    public DrainOutboxTests()
    {
        _connection.Open();
        var services = new ServiceCollection();
        services.AddDbContext<LedgerDbContext>(options => options.UseSqlite(_connection));
        services.AddSingleton<IClock>(new FixedClock());
        services.AddSingleton<IOutboxMessageHandler>(_handler);
        services.AddScoped<IModuleOutbox, LedgerOutboxDrainer>();
        _services = services.BuildServiceProvider();
        using var scope = _services.CreateScope();
        scope.ServiceProvider.GetRequiredService<LedgerDbContext>().Database.EnsureCreated();
    }

    [Fact]
    public async Task A_pending_event_is_delivered_once()
    {
        var integrationEvent = new ClassificationDecidedEvent(Guid.NewGuid(), DateTimeOffset.UnixEpoch, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 2);
        await using (var seed = _services.CreateAsyncScope())
        {
            var db = seed.ServiceProvider.GetRequiredService<LedgerDbContext>();
            db.Outbox.Add(new OutboxRow
            {
                EventId = integrationEvent.EventId,
                CorrelationId = integrationEvent.CorrelationId,
                OccurredUtc = integrationEvent.OccurredUtc,
                Type = typeof(ClassificationDecidedEvent).FullName!,
                Payload = JsonSerializer.Serialize(integrationEvent, new JsonSerializerOptions(JsonSerializerDefaults.Web)),
                NextAttemptUtc = integrationEvent.OccurredUtc
            });
            await db.SaveChangesAsync();
        }

        await using var run = _services.CreateAsyncScope();
        var drainer = run.ServiceProvider.GetRequiredService<IModuleOutbox>();
        Assert.Equal(1, await drainer.DrainAsync(CancellationToken.None));
        Assert.Equal(0, await drainer.DrainAsync(CancellationToken.None));
        Assert.Equal(integrationEvent.TransactionId, Assert.Single(_handler.Seen));
    }

    public void Dispose()
    {
        _services.Dispose();
        _connection.Dispose();
    }

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UnixEpoch;
    }

    private sealed class RecordingHandler : IOutboxMessageHandler
    {
        public List<Guid> Seen { get; } = [];
        public string EventType => typeof(ClassificationDecidedEvent).FullName!;

        public Task HandleAsync(string payload, CancellationToken cancellationToken)
        {
            var integrationEvent = JsonSerializer.Deserialize<ClassificationDecidedEvent>(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            Seen.Add(integrationEvent!.TransactionId);
            return Task.CompletedTask;
        }
    }
}
