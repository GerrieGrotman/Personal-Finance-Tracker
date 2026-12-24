using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Adapters.Slices.ListCards;
using FinanceApp.Ledger.Adapters.Slices.ListTransactions;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.AddAccount;
using FinanceApp.Ledger.Application.Slices.AddCard;
using FinanceApp.Ledger.Application.Slices.ImportStatement;
using FinanceApp.Ledger.Application.Slices.ListCards;
using FinanceApp.Ledger.Application.Slices.ListTransactions;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Ledger.Adapters.IntegrationTests.Slices.ListTransactions;

public sealed class ListTransactionsTests : IDisposable
{
    private static readonly Guid OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid PartnerId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _services;
    private readonly MutableUser _user = new();

    public ListTransactionsTests()
    {
        _connection.Open();
        var services = new ServiceCollection();
        services.AddDbContext<LedgerDbContext>(options => options.UseSqlite(_connection));
        services.AddScoped<IAccountRepository, SqlAccountRepository>();
        services.AddSingleton<FinanceApp.Ledger.Application.Ports.INumberProtector, TestNumberProtector>();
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
        services.AddScoped<ICommandHandler<AddCardCommand, AddCardResult>, AddCardCommandHandler>();
        services.AddScoped<ICommandHandler<ImportStatementCommand, ImportStatementResult>, ImportStatementCommandHandler>();
        services.AddScoped<IScopedQueryHandler<ListCardsQuery, IReadOnlyList<CardListItemDto>>, ListCardsQueryHandler>();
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
    public async Task Listing_transactions_filters_text_and_hides_a_totals_only_share()
    {
        var accountId = await AddAccountAsync(OwnerId, "Owner cheque");
        await ImportAsync(OwnerId, accountId, "Corner Grocer", -80m);
        await ImportAsync(OwnerId, accountId, "Town Pharmacy", -40m);
        var cardId = await AddCardAsync(OwnerId, accountId);

        var ownerRows = await ListAsync(Scope(OwnerId, accountId, AccountAccessLevel.Transactions), "Grocer");
        Assert.Single(ownerRows);
        Assert.Equal("Corner Grocer", ownerRows[0].Description);
        Assert.Null(ownerRows[0].Time);

        var totalsOnly = await ListAsync(Scope(PartnerId, accountId, AccountAccessLevel.Totals), null);
        Assert.Empty(totalsOnly);

        var cards = await ListCardsAsync(Scope(OwnerId, accountId, AccountAccessLevel.Totals));
        Assert.Equal(cardId, Assert.Single(cards).CardId);
        Assert.Equal("****1001", cards[0].Masked);
    }

    private async Task<Guid> AddAccountAsync(Guid owner, string name)
    {
        await using var scope = _services.CreateAsyncScope();
        _user.Id = new UserId(owner);
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<AddAccountCommand, AddAccountResult>>();
        var result = await handler.Handle(new AddAccountCommand(name, "Example Bank", "cheque", "****1001", 2000m, new DateOnly(2026, 3, 1)), CancellationToken.None);
        return result.Value.AccountId;
    }

    private async Task ImportAsync(Guid owner, Guid accountId, string description, decimal amount)
    {
        await using var scope = _services.CreateAsyncScope();
        _user.Id = new UserId(owner);
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<ImportStatementCommand, ImportStatementResult>>();
        var result = await handler.Handle(new ImportStatementCommand(accountId, [new ImportRow(new DateOnly(2026, 10, 15), null, "statement", description, amount, 1000m)]), CancellationToken.None);
        Assert.Equal(1, result.Value.Added);
    }

    private async Task<Guid> AddCardAsync(Guid owner, Guid accountId)
    {
        await using var scope = _services.CreateAsyncScope();
        _user.Id = new UserId(owner);
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<AddCardCommand, AddCardResult>>();
        var result = await handler.Handle(new AddCardCommand(accountId, "1001", "Owner card"), CancellationToken.None);
        return result.Value.CardId;
    }

    private async Task<IReadOnlyList<TransactionListItemDto>> ListAsync(AccessScope scope, string? text)
    {
        await using var scopeHandle = _services.CreateAsyncScope();
        var handler = scopeHandle.ServiceProvider.GetRequiredService<IScopedQueryHandler<ListTransactionsQuery, IReadOnlyList<TransactionListItemDto>>>();
        return await handler.Handle(new ListTransactionsQuery(null, null, null, text), scope, CancellationToken.None);
    }

    private async Task<IReadOnlyList<CardListItemDto>> ListCardsAsync(AccessScope scope)
    {
        await using var scopeHandle = _services.CreateAsyncScope();
        var handler = scopeHandle.ServiceProvider.GetRequiredService<IScopedQueryHandler<ListCardsQuery, IReadOnlyList<CardListItemDto>>>();
        return await handler.Handle(new ListCardsQuery(null), scope, CancellationToken.None);
    }

    private static AccessScope Scope(Guid userId, Guid accountId, AccountAccessLevel level) =>
        AccessScope.Create(new UserId(userId), false, [Right.View], null, new Dictionary<Guid, AccountAccessLevel> { [accountId] = level });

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

file sealed class TestNumberProtector : FinanceApp.Ledger.Application.Ports.INumberProtector
{
    public bool IsConfigured => false;

    public string Protect(string plainNumber) => throw new NotSupportedException();

    public string Unprotect(string protectedNumber) => throw new NotSupportedException();
}
