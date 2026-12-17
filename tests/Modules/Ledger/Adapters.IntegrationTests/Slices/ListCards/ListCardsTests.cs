using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Adapters.Slices.ListCards;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.AddAccount;
using FinanceApp.Ledger.Application.Slices.AddCard;
using FinanceApp.Ledger.Application.Slices.ListCards;
using FinanceApp.Ledger.Contracts.Api;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Ledger.Adapters.IntegrationTests.Slices.ListCards;

public sealed class ListCardsTests : IDisposable
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _services;
    private readonly MutableUser _user = new();

    public ListCardsTests()
    {
        _connection.Open();
        var services = new ServiceCollection();
        services.AddDbContext<LedgerDbContext>(options => options.UseSqlite(_connection));
        services.AddScoped<IAccountRepository, SqlAccountRepository>();
        services.AddSingleton<FinanceApp.Ledger.Application.Ports.INumberProtector, TestNumberProtector>();
        services.AddScoped<ICardRepository, SqlCardRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IIntegrationEventOutbox, EfLedgerOutbox>();
        services.AddSingleton<ICorrelationId>(new FixedCorrelation());
        services.AddScoped<ICommandHandler<AddAccountCommand, AddAccountResult>, AddAccountCommandHandler>();
        services.AddScoped<ICommandHandler<AddCardCommand, AddCardResult>, AddCardCommandHandler>();
        services.AddScoped<IScopedQueryHandler<ListCardsQuery, IReadOnlyList<CardListItemDto>>, ListCardsQueryHandler>();
        services.AddSingleton<IClock>(new FixedClock(DateTimeOffset.UnixEpoch));
        services.AddSingleton<IIdGenerator, GuidIdGenerator>();
        services.AddScoped<ICurrentUser>(_ => _user);
        _services = services.BuildServiceProvider();
        using var scope = _services.CreateScope();
        scope.ServiceProvider.GetRequiredService<LedgerDbContext>().Database.EnsureCreated();
    }

    [Fact]
    public async Task Listing_cards_returns_the_mask_for_the_owner_only()
    {
        var owner = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var accountId = await AddAccountAsync(owner);
        await AddCardAsync(owner, accountId);

        var rows = await ListAsync(AccessScope.Create(new UserId(owner), false, [Right.View], null, null));
        var other = await ListAsync(AccessScope.Create(new UserId(Guid.Parse("22222222-2222-2222-2222-222222222222")), true, [Right.View], null, null));

        Assert.Equal("****1001", Assert.Single(rows).Masked);
        Assert.Empty(other);
    }

    private async Task<Guid> AddAccountAsync(Guid owner)
    {
        await using var scope = _services.CreateAsyncScope();
        _user.Id = new UserId(owner);
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<AddAccountCommand, AddAccountResult>>();
        var result = await handler.Handle(new AddAccountCommand("Owner cheque", "Example Bank", "cheque", "****1001", 10m, new DateOnly(2026, 3, 1)), CancellationToken.None);
        return result.Value.AccountId;
    }

    private async Task AddCardAsync(Guid owner, Guid accountId)
    {
        await using var scope = _services.CreateAsyncScope();
        _user.Id = new UserId(owner);
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<AddCardCommand, AddCardResult>>();
        Assert.True((await handler.Handle(new AddCardCommand(accountId, "1001", "Owner card"), CancellationToken.None)).IsSuccess);
    }

    private async Task<IReadOnlyList<CardListItemDto>> ListAsync(AccessScope scope)
    {
        await using var handle = _services.CreateAsyncScope();
        var handler = handle.ServiceProvider.GetRequiredService<IScopedQueryHandler<ListCardsQuery, IReadOnlyList<CardListItemDto>>>();
        return await handler.Handle(new ListCardsQuery(null), scope, CancellationToken.None);
    }

    public void Dispose() { _services.Dispose(); _connection.Dispose(); }

    private sealed class MutableUser : ICurrentUser
    {
        public UserId Id { get; set; } = UserId.Empty;
        public bool IsAppOwner => false;
    }

    private sealed class FixedClock(DateTimeOffset now) : IClock { public DateTimeOffset UtcNow => now; }
    private sealed class GuidIdGenerator : IIdGenerator { public Guid NewGuid() => Guid.NewGuid(); }
    private sealed class FixedCorrelation : ICorrelationId { public Guid Current { get; } = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"); }
}

file sealed class TestNumberProtector : FinanceApp.Ledger.Application.Ports.INumberProtector
{
    public bool IsConfigured => false;

    public string Protect(string plainNumber) => throw new NotSupportedException();

    public string Unprotect(string protectedNumber) => throw new NotSupportedException();
}
