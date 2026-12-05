namespace FinanceApp.BuildingBlocks.Infrastructure.Messaging.Dispatch;

/// <summary>
/// Outer-ring delivery. Module code must not reference this namespace (AT-17, R-57).
/// Phase 0 enqueues rows and does not drain them: there is no consumer yet, and there is no timer.
/// </summary>
public interface IEventDispatcher
{
    Task DispatchAsync(
        string type,
        string payload,
        Guid eventId,
        Guid correlationId,
        CancellationToken cancellationToken);
}

public sealed class OutboxDispatcher
{
    public Task<int> DrainAsync(string schema, TimeSpan budget, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(schema);
        _ = budget;
        _ = cancellationToken;
        return Task.FromResult(0);
    }
}
