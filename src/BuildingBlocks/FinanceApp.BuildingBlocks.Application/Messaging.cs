using FinanceApp.BuildingBlocks.Contracts;
using FinanceApp.BuildingBlocks.Domain;

namespace FinanceApp.BuildingBlocks.Application;

public interface ICommand<TResult>;

public interface ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    Task<Result<TResult>> Handle(TCommand command, CancellationToken cancellationToken);
}

public interface IQuery<TResult>;

public interface IScopedQueryHandler<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    Task<TResult> Handle(TQuery query, AccessScope scope, CancellationToken cancellationToken);
}

public interface IUnscopedQueryHandler<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    Task<TResult> Handle(TQuery query, CancellationToken cancellationToken);
}

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class UnscopedAttribute(string reason) : Attribute
{
    public string Reason { get; } = reason;
}

public enum Right
{
    Upload,
    View,
    EditCategory,
    ManageAccounts
}

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RequiresRightAttribute(Right right) : Attribute
{
    public Right Right { get; } = right;
}

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public interface IIdGenerator
{
    Guid NewGuid();
}

public interface ICorrelationId
{
    Guid Current { get; }
}

public interface ICurrentUser
{
    UserId Id { get; }

    bool IsAppOwner { get; }
}

public interface IAccessScopeProvider
{
    Task<AccessScope> CurrentAsync(CancellationToken cancellationToken);
}

public interface IIntegrationEventOutbox
{
    Task EnqueueAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken);
}

public interface IOutboxMessageHandler
{
    string EventType { get; }

    Task HandleAsync(string payload, CancellationToken cancellationToken);
}

public interface IModuleOutbox
{
    Task<int> DrainAsync(CancellationToken cancellationToken);
}

public interface ISender
{
    Task<Result<TResult>> Send<TResult>(ICommand<TResult> command, CancellationToken cancellationToken);

    Task<TResult> Query<TResult>(IQuery<TResult> query, CancellationToken cancellationToken);
}
