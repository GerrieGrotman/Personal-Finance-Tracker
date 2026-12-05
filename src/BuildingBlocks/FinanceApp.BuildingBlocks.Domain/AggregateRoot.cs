namespace FinanceApp.BuildingBlocks.Domain;

public interface IDomainEvent
{
    DateTimeOffset OccurredUtc { get; }
}

public abstract class AggregateRoot<TId>
{
    private readonly List<IDomainEvent> _events = [];

    protected AggregateRoot(TId id) => Id = id;

    public TId Id { get; }

    public IReadOnlyList<IDomainEvent> DomainEvents => _events;

    protected void Raise(IDomainEvent domainEvent) => _events.Add(domainEvent);

    public void ClearDomainEvents() => _events.Clear();
}
