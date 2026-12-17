using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Adapters.Slices.ListAccounts;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.AddAccount;
using FinanceApp.Ledger.Application.Slices.ListAccounts;
using FinanceApp.Ledger.Contracts.Api;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Ledger.Adapters.IntegrationTests.Slices.ListAccounts;

public sealed class ListAccountsTests : IDisposable
{
    private static readonly Guid OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid PartnerId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _services;
    private readonly MutableUser _user = new();

    public ListAccountsTests()
    {
        _connection.Open();
        var services = new ServiceCollection();
        services.AddDbContext<LedgerDbContext>(options => options.UseSqlite(_connection));
        services.AddScoped<IAccountRepository, SqlAccountRepository>();
        services.AddSingleton<FinanceApp.Ledger.Application.Ports.INumberProtector, TestNumberProtector>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IIntegrationEventOutbox, EfLedgerOutbox>();
        services.AddScoped<ICommandHandler<AddAccountCommand, AddAccountResult>, AddAccountCommandHandler>();
        services.AddScoped<IScopedQueryHandler<ListAccountsQuery, IReadOnlyList<AccountListItemDto>>, ListAccountsQueryHandler>();
        services.AddSingleton<IClock>(new FixedClock(new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero)));
        services.AddSingleton<IIdGenerator, GuidIdGenerator>();
        services.AddScoped<ICurrentUser>(_ => _user);
        services.AddSingleton<ICorrelationId>(new FixedCorrelation(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb")));
        _services = services.BuildServiceProvider();
        using var scope = _services.CreateScope();
        scope.ServiceProvider.GetRequiredService<LedgerDbContext>().Database.EnsureCreated();
    }

    [Fact]
    public async Task Listing_accounts_projects_the_display_name_and_owner()
    {
        await AddAsync(OwnerId, "Owner cheque", "****1001", 2000m);

        var rows = await ListAsync(Scope(OwnerId));

        var row = Assert.Single(rows);
        Assert.Equal("Owner cheque", row.DisplayName);
        Assert.Equal("Example Bank", row.Institution);
        Assert.Equal("Cheque", row.Type);
        Assert.Equal("****1001", row.MaskedNumber);
        Assert.Equal(2000.00m, row.OpeningBalance);
        Assert.Equal(new DateOnly(2026, 3, 1), row.OpeningDate);
        Assert.Equal(OwnerId, row.OwnerId);
    }

    [Fact]
    public async Task Listing_accounts_filters_by_display_name()
    {
        await AddAsync(OwnerId, "Owner cheque", "****1001", 2000m);
        await AddAsync(OwnerId, "Owner card", "****1002", -50m);

        var rows = await ListAsync(Scope(OwnerId), "card");

        var row = Assert.Single(rows);
        Assert.Equal("Owner card", row.DisplayName);
    }

    [Fact]
    public async Task Listing_accounts_hides_another_users_unshared_account()
    {
        await AddAsync(OwnerId, "Owner cheque", "****1001", 2000m);
        await AddAsync(PartnerId, "Partner savings", "****2002", 500m);

        var rows = await ListAsync(Scope(PartnerId));

        var row = Assert.Single(rows);
        Assert.Equal("Partner savings", row.DisplayName);
    }

    [Fact]
    public async Task The_app_owner_does_not_see_an_unshared_account()
    {
        await AddAsync(PartnerId, "Partner savings", "****2002", 500m);

        var scope = AccessScope.Create(
            new UserId(OwnerId),
            isAppOwner: true,
            [Right.View, Right.ManageAccounts],
            categories: null,
            accountGrants: new Dictionary<Guid, AccountAccessLevel>());

        var rows = await ListAsync(scope);

        Assert.Empty(rows);
    }

    [Fact]
    public async Task A_totals_only_share_is_visible_on_the_account_list()
    {
        var sharedId = await AddAsync(OwnerId, "Owner cheque", "****1001", 2000m);
        await AddAsync(PartnerId, "Partner savings", "****2002", 500m);

        var scope = AccessScope.Create(
            new UserId(PartnerId),
            isAppOwner: false,
            [Right.View],
            categories: null,
            accountGrants: new Dictionary<Guid, AccountAccessLevel>
            {
                [sharedId] = AccountAccessLevel.Totals
            });

        var rows = await ListAsync(scope);

        Assert.Equal(2, rows.Count);
        Assert.Contains(rows, row => row.DisplayName == "Owner cheque");
        Assert.Contains(rows, row => row.DisplayName == "Partner savings");
    }

    [Fact]
    public async Task Enqueue_is_atomic_with_the_aggregate_save()
    {
        await using var scope = _services.CreateAsyncScope();
        _user.Id = new UserId(OwnerId);
        var db = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<AddAccountCommand, AddAccountResult>>();
        await using var transaction = await db.Database.BeginTransactionAsync();

        var result = await handler.Handle(Command("Owner cheque", "****1001", 2000m), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, await db.Accounts.CountAsync());
        Assert.Equal(1, await db.Outbox.CountAsync());

        await transaction.RollbackAsync();

        Assert.Equal(0, await db.Accounts.CountAsync());
        Assert.Equal(0, await db.Outbox.CountAsync());
    }

    private async Task<Guid> AddAsync(Guid ownerId, string name, string masked, decimal amount)
    {
        await using var scope = _services.CreateAsyncScope();
        _user.Id = new UserId(ownerId);
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<AddAccountCommand, AddAccountResult>>();
        var result = await handler.Handle(Command(name, masked, amount), CancellationToken.None);
        Assert.True(result.IsSuccess);
        return result.Value.AccountId;
    }

    private async Task<IReadOnlyList<AccountListItemDto>> ListAsync(AccessScope scope, string? filter = null)
    {
        await using var queryScope = _services.CreateAsyncScope();
        var handler = queryScope.ServiceProvider
            .GetRequiredService<IScopedQueryHandler<ListAccountsQuery, IReadOnlyList<AccountListItemDto>>>();
        return await handler.Handle(new ListAccountsQuery(filter), scope, CancellationToken.None);
    }

    private static AccessScope Scope(Guid userId) =>
        AccessScope.Create(new UserId(userId), false, [Right.View], null, null);

    private static AddAccountCommand Command(string name, string masked, decimal amount) =>
        new(name, "Example Bank", "cheque", masked, amount, new DateOnly(2026, 3, 1));

    public void Dispose()
    {
        _services.Dispose();
        _connection.Dispose();
    }

    private sealed class MutableUser : ICurrentUser
    {
        public UserId Id { get; set; } = UserId.Empty;

        public bool IsAppOwner { get; set; }
    }

    private sealed class FixedClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow => now;
    }

    private sealed class GuidIdGenerator : IIdGenerator
    {
        public Guid NewGuid() => Guid.NewGuid();
    }

    private sealed class FixedCorrelation(Guid current) : ICorrelationId
    {
        public Guid Current { get; } = current;
    }
}

file sealed class TestNumberProtector : FinanceApp.Ledger.Application.Ports.INumberProtector
{
    public bool IsConfigured => false;

    public string Protect(string plainNumber) => throw new NotSupportedException();

    public string Unprotect(string protectedNumber) => throw new NotSupportedException();
}
