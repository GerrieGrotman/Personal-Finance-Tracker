using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.BuildingBlocks.Infrastructure.Pipeline;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.BuildingBlocks.Infrastructure;

public interface IRequestUserSource
{
    void Set(Guid userId, bool isAppOwner);
}

public interface ICorrelationContext
{
    Guid Current { get; }

    void Set(Guid correlationId);
}

public static class FinanceInfrastructure
{
    public static IServiceCollection AddFinanceInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IIdGenerator, GuidIdGenerator>();
        services.AddScoped<RequestUser>();
        services.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<RequestUser>());
        services.AddScoped<IRequestUserSource>(sp => sp.GetRequiredService<RequestUser>());
        services.AddScoped<IAccessScopeProvider, EmptyAccessScopeProvider>();
        services.AddScoped<RequestCorrelation>();
        services.AddScoped<ICorrelationId>(sp => sp.GetRequiredService<RequestCorrelation>());
        services.AddScoped<ICorrelationContext>(sp => sp.GetRequiredService<RequestCorrelation>());
        services.AddScoped<ISender, Sender>();
        return services;
    }
}

internal sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

internal sealed class GuidIdGenerator : IIdGenerator
{
    public Guid NewGuid() => Guid.NewGuid();
}

internal sealed class RequestUser : ICurrentUser, IRequestUserSource
{
    public UserId Id { get; private set; } = UserId.Empty;

    public bool IsAppOwner { get; private set; }

    public void Set(Guid userId, bool isAppOwner)
    {
        Id = new UserId(userId);
        IsAppOwner = isAppOwner;
    }
}

/// <summary>Fail closed until Identity replaces this registration with the composed provider.</summary>
internal sealed class EmptyAccessScopeProvider(ICurrentUser user) : IAccessScopeProvider
{
    public Task<AccessScope> CurrentAsync(CancellationToken cancellationToken) =>
        Task.FromResult(AccessScope.Create(user.Id, user.IsAppOwner, [Right.View], [], new Dictionary<Guid, AccountAccessLevel>()));
}

internal sealed class RequestCorrelation : ICorrelationId, ICorrelationContext
{
    public Guid Current { get; private set; }

    public void Set(Guid correlationId) => Current = correlationId;
}
