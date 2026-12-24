using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Adapters.Slices.GetTransaction;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.AddAccount;
using FinanceApp.Ledger.Application.Slices.GetTransaction;
using FinanceApp.Ledger.Application.Slices.ImportStatement;
using FinanceApp.Ledger.Application.Slices.SplitTransaction;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;
using FinanceApp.Ledger.Domain.Transactions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Ledger.Adapters.IntegrationTests.Slices.GetTransaction;

public sealed class GetTransactionTests : IDisposable
{
    private static readonly Guid OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid PartnerId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid Improvements = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid Wages = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _services;
    private readonly MutableUser _user = new();

    public GetTransactionTests()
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
        services.AddScoped<IAllocationWriter, SqlAllocationWriter>();
        services.AddSingleton<ICategorisationApi>(new FakeClassifier());
        services.AddSingleton<ICategorisationQueries>(new FakeCategories());
        services.AddScoped<ICommandHandler<AddAccountCommand, AddAccountResult>, AddAccountCommandHandler>();
        services.AddScoped<ICommandHandler<ImportStatementCommand, ImportStatementResult>, ImportStatementCommandHandler>();
        services.AddScoped<ICommandHandler<SplitTransactionCommand, SplitTransactionResult>, SplitTransactionCommandHandler>();
        services.AddScoped<IScopedQueryHandler<GetTransactionQuery, TransactionDetailDto?>, GetTransactionQueryHandler>();
        services.AddSingleton<IClock>(new FixedClock(new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero)));
        services.AddSingleton<IIdGenerator, GuidIdGenerator>();
        services.AddScoped<ICurrentUser>(_ => _user);
        services.AddSingleton<ICorrelationId>(new FixedCorrelation());
        _services = services.BuildServiceProvider();
        using var scope = _services.CreateScope();
        scope.ServiceProvider.GetRequiredService<LedgerDbContext>().Database.EnsureCreated();
    }

    [Fact]
    public async Task A_partial_percentage_split_keeps_the_unallocated_remainder_and_the_work_note()
    {
        var (accountId, transactionId) = await SeedPaymentAsync();
        await SplitAsync(transactionId, [new AllocationLine(Improvements, 0, null, 40.00m, "Built a wall")], staff: true, workNote: "Yard crew");

        var detail = await GetAsync(Scope(OwnerId, accountId), transactionId);
        Assert.NotNull(detail);
        Assert.True(detail.StaffPayment);
        Assert.Equal("Yard crew", detail.WorkNote);
        Assert.Equal(40.00m, detail.AllocatedPercent);
        Assert.Equal(60.00m, detail.RemainingPercent);
        Assert.Contains(detail.Allocations, line => line.ChartId == Improvements && line.Note == "Built a wall" && line.Amount == -40.00m);
        Assert.Contains(detail.Allocations, line => line.ChartId == AllocationSplit.UnallocatedId && line.Amount == -60.00m);
    }

    [Fact]
    public async Task Reaching_one_hundred_percent_leaves_nothing_unallocated()
    {
        var (accountId, transactionId) = await SeedPaymentAsync();
        await SplitAsync(transactionId,
        [
            new AllocationLine(Improvements, 0, null, 40.00m, "Roof repair"),
            new AllocationLine(Wages, 0, null, 60.00m, "Farm maintenance")
        ], staff: true, workNote: "Yard crew");

        var detail = await GetAsync(Scope(OwnerId, accountId), transactionId);
        Assert.NotNull(detail);
        Assert.Equal(0.00m, detail.RemainingPercent);
        Assert.DoesNotContain(detail.Allocations, line => line.ChartId == AllocationSplit.UnallocatedId);
        Assert.Contains(detail.Allocations, line => line.Note == "Farm maintenance");
    }

    [Fact]
    public async Task Percentages_over_one_hundred_are_rejected()
    {
        var (_, transactionId) = await SeedPaymentAsync();
        await using var scope = _services.CreateAsyncScope();
        _user.Id = new UserId(OwnerId);
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<SplitTransactionCommand, SplitTransactionResult>>();
        var result = await handler.Handle(new SplitTransactionCommand(transactionId,
        [
            new AllocationLine(Improvements, 0, null, 70.00m, null),
            new AllocationLine(Wages, 0, null, 40.00m, null)
        ]), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Ledger.Split.PercentOver", result.Error.Code);
    }

    [Fact]
    public async Task The_app_owner_does_not_see_another_users_unshared_transaction()
    {
        var (accountId, transactionId) = await SeedPaymentAsync();
        var hidden = await GetAsync(Scope(PartnerId, accountId, grant: false), transactionId);
        Assert.Null(hidden);
        var owner = await GetAsync(Scope(OwnerId, accountId), transactionId);
        Assert.NotNull(owner);
    }

    private async Task<(Guid AccountId, Guid TransactionId)> SeedPaymentAsync()
    {
        await using var scope = _services.CreateAsyncScope();
        _user.Id = new UserId(OwnerId);
        var accounts = scope.ServiceProvider.GetRequiredService<ICommandHandler<AddAccountCommand, AddAccountResult>>();
        var opened = await accounts.Handle(new AddAccountCommand("Owner cheque", "Example Bank", "cheque", "****1001", 2000m, new DateOnly(2026, 3, 1)), CancellationToken.None);
        var import = scope.ServiceProvider.GetRequiredService<ICommandHandler<ImportStatementCommand, ImportStatementResult>>();
        await import.Handle(new ImportStatementCommand(opened.Value.AccountId, [new ImportRow(new DateOnly(2026, 10, 15), null, "statement", "Yard crew wage", -100.00m, 1900m)]), CancellationToken.None);
        var db = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();
        var transactionId = db.Transactions.Single().Id;
        return (opened.Value.AccountId, transactionId);
    }

    private async Task SplitAsync(Guid transactionId, IReadOnlyList<AllocationLine> lines, bool staff, string? workNote)
    {
        await using var scope = _services.CreateAsyncScope();
        _user.Id = new UserId(OwnerId);
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<SplitTransactionCommand, SplitTransactionResult>>();
        var result = await handler.Handle(new SplitTransactionCommand(transactionId, lines, staff, workNote), CancellationToken.None);
        Assert.True(result.IsSuccess);
    }

    private async Task<TransactionDetailDto?> GetAsync(AccessScope scope, Guid transactionId)
    {
        await using var scopeHandle = _services.CreateAsyncScope();
        var handler = scopeHandle.ServiceProvider.GetRequiredService<IScopedQueryHandler<GetTransactionQuery, TransactionDetailDto?>>();
        return await handler.Handle(new GetTransactionQuery(transactionId), scope, CancellationToken.None);
    }

    private static AccessScope Scope(Guid userId, Guid accountId, bool grant = true) =>
        AccessScope.Create(
            new UserId(userId),
            userId == OwnerId,
            [Right.View],
            null,
            grant ? new Dictionary<Guid, AccountAccessLevel> { [accountId] = AccountAccessLevel.Transactions } : new Dictionary<Guid, AccountAccessLevel>(),
            seesAllCategories: true);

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
