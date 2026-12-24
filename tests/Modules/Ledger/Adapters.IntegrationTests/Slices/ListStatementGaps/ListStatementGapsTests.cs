using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Adapters.Slices.ListAccounts;
using FinanceApp.Ledger.Adapters.Slices.ListStatementGaps;
using FinanceApp.Ledger.Adapters.Slices.ListTransactions;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.AddAccount;
using FinanceApp.Ledger.Application.Slices.ImportStatement;
using FinanceApp.Ledger.Application.Slices.ListAccounts;
using FinanceApp.Ledger.Application.Slices.ListStatementGaps;
using FinanceApp.Ledger.Application.Slices.ListTransactions;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Ledger.Adapters.IntegrationTests.Slices.ListStatementGaps;

public sealed class ListStatementGapsTests : IDisposable
{
    private static readonly Guid OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _services;
    private readonly MutableUser _user = new();

    public ListStatementGapsTests()
    {
        _connection.Open();
        var services = new ServiceCollection();
        services.AddDbContext<LedgerDbContext>(options => options.UseSqlite(_connection));
        services.AddScoped<IAccountRepository, SqlAccountRepository>();
        services.AddSingleton<INumberProtector, TestNumberProtector>();
        services.AddScoped<ICardRepository, SqlCardRepository>();
        services.AddScoped<ITransactionRepository, SqlTransactionRepository>();
        services.AddScoped<IBalanceSnapshotRepository, SqlBalanceSnapshotRepository>();
        services.AddScoped<IStatementRepository, SqlStatementRepository>();
        services.AddSingleton<FinanceApp.Documents.Contracts.IStatementFileStore, MemoryStatementFileStore>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IIntegrationEventOutbox, EfLedgerOutbox>();
        services.AddSingleton<ICategorisationApi>(new FakeClassifier());
        services.AddSingleton<ICategorisationQueries>(new FakeCategories());
        services.AddScoped<IAllocationWriter, SqlAllocationWriter>();
        services.AddScoped<ICommandHandler<AddAccountCommand, AddAccountResult>, AddAccountCommandHandler>();
        services.AddScoped<ICommandHandler<ImportStatementCommand, ImportStatementResult>, ImportStatementCommandHandler>();
        services.AddScoped<IScopedQueryHandler<ListAccountsQuery, IReadOnlyList<AccountListItemDto>>, ListAccountsQueryHandler>();
        services.AddScoped<IScopedQueryHandler<ListStatementGapsQuery, IReadOnlyList<StatementGapDto>>, ListStatementGapsQueryHandler>();
        services.AddScoped<IScopedQueryHandler<ListTransactionsQuery, IReadOnlyList<TransactionListItemDto>>, ListTransactionsQueryHandler>();
        services.AddSingleton<IClock>(new FixedClock(new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero)));
        services.AddSingleton<IIdGenerator, GuidIdGenerator>();
        services.AddScoped<ICurrentUser>(_ => _user);
        services.AddSingleton<ICorrelationId>(new FixedCorrelation());
        _services = services.BuildServiceProvider();
        using var scope = _services.CreateScope();
        scope.ServiceProvider.GetRequiredService<LedgerDbContext>().Database.EnsureCreated();
    }

    [Fact]
    public async Task An_account_can_be_opened_without_an_opening_balance_or_date()
    {
        var accountId = await AddAccountAsync(null, null);
        var row = Assert.Single(await ListAccountsAsync());
        Assert.Equal(accountId, row.AccountId);
        Assert.Null(row.OpeningBalance);
        Assert.Null(row.OpeningDate);
        Assert.Null(row.CurrentBalance);
    }

    [Fact]
    public async Task Statement_twenty_then_ten_keeps_the_newer_balance_and_reports_the_gap()
    {
        var accountId = await AddAccountAsync(null, null);
        await ImportAsync(accountId, 20, new DateOnly(2026, 10, 15), "Town Pharmacy", -40m, 1500m, new DateOnly(2026, 10, 31), 1800m, 1500m);
        var afterTwenty = Assert.Single(await ListAccountsAsync());
        Assert.Equal(1500m, afterTwenty.CurrentBalance);
        Assert.Equal(new DateOnly(2026, 10, 31), afterTwenty.CurrentAsOf);
        Assert.Equal(1500m, Assert.Single(await ListTransactionsAsync()).Balance);

        await ImportAsync(accountId, 10, new DateOnly(2026, 3, 15), "Corner Grocer", -80m, 2100m, new DateOnly(2026, 3, 31), 2000m, 2100m);
        var afterTen = Assert.Single(await ListAccountsAsync());
        Assert.Equal(1500m, afterTen.CurrentBalance);
        Assert.Equal(new DateOnly(2026, 10, 31), afterTen.CurrentAsOf);
        Assert.Equal(2000m, afterTen.EarliestOpeningBalance);
        Assert.Contains(afterTen.Gaps!, gap => gap == "Missing statements: 11–19");
        var rows = await ListTransactionsAsync();
        Assert.Contains(rows, row => row.Description == "Town Pharmacy" && row.Balance == 1500m);
        Assert.Contains(rows, row => row.Description == "Corner Grocer" && row.Balance == 2100m);

        var opening = 2100m;
        for (var number = 11; number <= 19; number++)
        {
            var closing = number == 19 ? 1800m : opening - 10m;
            await ImportAsync(accountId, number, new DateOnly(2026, 4, 1).AddDays(number - 11), "Month " + number, -10m, closing, new DateOnly(2026, 4, 15).AddDays(number - 11), opening, closing);
            opening = closing;
        }

        var closed = Assert.Single(await ListGapsAsync());
        Assert.Empty(closed.Notices);
        Assert.Equal(1500m, closed.CurrentBalance);
    }

    [Fact]
    public async Task The_gap_list_hides_another_users_account()
    {
        await AddAccountAsync(null, null);
        var hidden = await ListGapsAsync(Guid.Parse("22222222-2222-2222-2222-222222222222"));
        Assert.Empty(hidden);
    }

    private async Task<Guid> AddAccountAsync(decimal? opening, DateOnly? date)
    {
        await using var scope = _services.CreateAsyncScope();
        _user.Id = new UserId(OwnerId);
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<AddAccountCommand, AddAccountResult>>();
        var result = await handler.Handle(new AddAccountCommand("Owner cheque", "Example Bank", "cheque", "****1001", opening, date), CancellationToken.None);
        Assert.True(result.IsSuccess);
        return result.Value.AccountId;
    }

    private async Task ImportAsync(Guid accountId, int number, DateOnly date, string description, decimal amount, decimal balance, DateOnly closingDate, decimal opening, decimal closing)
    {
        await using var scope = _services.CreateAsyncScope();
        _user.Id = new UserId(OwnerId);
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<ImportStatementCommand, ImportStatementResult>>();
        var result = await handler.Handle(
            new ImportStatementCommand(accountId, [new ImportRow(date, null, "statement", description, amount, balance)], closingDate, closing, number, opening),
            CancellationToken.None);
        Assert.True(result.IsSuccess);
    }

    private async Task<IReadOnlyList<AccountListItemDto>> ListAccountsAsync()
    {
        await using var scope = _services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<IScopedQueryHandler<ListAccountsQuery, IReadOnlyList<AccountListItemDto>>>();
        return await handler.Handle(new ListAccountsQuery(null), Scope(OwnerId), CancellationToken.None);
    }

    private async Task<IReadOnlyList<StatementGapDto>> ListGapsAsync(Guid? userId = null)
    {
        await using var scope = _services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<IScopedQueryHandler<ListStatementGapsQuery, IReadOnlyList<StatementGapDto>>>();
        return await handler.Handle(new ListStatementGapsQuery(null), Scope(userId ?? OwnerId), CancellationToken.None);
    }

    private async Task<IReadOnlyList<TransactionListItemDto>> ListTransactionsAsync()
    {
        await using var scope = _services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<IScopedQueryHandler<ListTransactionsQuery, IReadOnlyList<TransactionListItemDto>>>();
        return await handler.Handle(new ListTransactionsQuery(null, null, null, null), Scope(OwnerId), CancellationToken.None);
    }

    private static AccessScope Scope(Guid userId) =>
        AccessScope.Create(new UserId(userId), false, [Right.View], null, null, seesAllCategories: true);

    public void Dispose()
    {
        _services.Dispose();
        _connection.Dispose();
    }

    private sealed class MutableUser : ICurrentUser
    {
        public UserId Id { get; set; } = UserId.Empty;
        public bool IsAppOwner => false;
    }

    private sealed class FixedClock(DateTimeOffset now) : IClock { public DateTimeOffset UtcNow => now; }
    private sealed class GuidIdGenerator : IIdGenerator { public Guid NewGuid() => Guid.NewGuid(); }
    private sealed class FixedCorrelation : ICorrelationId { public Guid Current { get; } = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"); }
    private sealed class FakeCategories : ICategorisationQueries
    {
        public Task<IReadOnlyList<CategoryCatalogueItem>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CategoryCatalogueItem>>([]);
    }

    private sealed class FakeClassifier : ICategorisationApi
    {
        public Task ClassifyAsync(IReadOnlyList<TransactionToClassify> rows, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task ProposeItemRuleAsync(string token, Guid chartId, CancellationToken cancellationToken) => Task.CompletedTask;
    }
}

file sealed class TestNumberProtector : INumberProtector
{
    public bool IsConfigured => false;
    public string Protect(string plainNumber) => throw new NotSupportedException();
    public string Unprotect(string protectedNumber) => throw new NotSupportedException();
}
