using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Documents.Contracts;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Adapters.Slices.ListStatements;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.AddAccount;
using FinanceApp.Ledger.Application.Slices.ImportStatement;
using FinanceApp.Ledger.Application.Slices.ListStatements;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Ledger.Adapters.IntegrationTests.Slices.ListStatements;

public sealed class ListStatementsTests : IDisposable
{
    private static readonly Guid OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _services;
    private readonly MutableUser _user = new();

    public ListStatementsTests()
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
        services.AddSingleton<IStatementFileStore, MemoryStatementFileStore>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IIntegrationEventOutbox, EfLedgerOutbox>();
        services.AddSingleton<ICategorisationApi>(new FakeClassifier());
        services.AddSingleton<ICategorisationQueries>(new FakeCategories());
        services.AddScoped<IAllocationWriter, SqlAllocationWriter>();
        services.AddScoped<ICommandHandler<AddAccountCommand, AddAccountResult>, AddAccountCommandHandler>();
        services.AddScoped<ICommandHandler<ImportStatementCommand, ImportStatementResult>, ImportStatementCommandHandler>();
        services.AddScoped<IScopedQueryHandler<ListStatementsQuery, IReadOnlyList<StatementListItemDto>>, ListStatementsQueryHandler>();
        services.AddSingleton<IClock>(new FixedClock(new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero)));
        services.AddSingleton<IIdGenerator, GuidIdGenerator>();
        services.AddScoped<ICurrentUser>(_ => _user);
        services.AddSingleton<ICorrelationId>(new FixedCorrelation());
        _services = services.BuildServiceProvider();
        using var scope = _services.CreateScope();
        scope.ServiceProvider.GetRequiredService<LedgerDbContext>().Database.EnsureCreated();
    }

    [Fact]
    public async Task Listing_statements_shows_a_stored_file_and_a_legacy_row_without_one()
    {
        var accountId = await AddAccountAsync();
        await ImportAsync(accountId, 10, withFile: false);
        await ImportAsync(accountId, 11, withFile: true);

        var rows = await ListAsync();

        Assert.Equal(2, rows.Count);
        Assert.Contains(rows, row => row.StatementNumber == 11 && row.HasFile && row.FileName == "cheque-nov.pdf");
        Assert.Contains(rows, row => row.StatementNumber == 10 && !row.HasFile);
    }

    [Fact]
    public async Task The_statement_list_hides_another_users_account()
    {
        var accountId = await AddAccountAsync();
        await ImportAsync(accountId, 10, withFile: true);

        var hidden = await ListAsync(Guid.Parse("22222222-2222-2222-2222-222222222222"));

        Assert.Empty(hidden);
    }

    private async Task<Guid> AddAccountAsync()
    {
        await using var scope = _services.CreateAsyncScope();
        _user.Id = new UserId(OwnerId);
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<AddAccountCommand, AddAccountResult>>();
        var result = await handler.Handle(new AddAccountCommand("Owner cheque", "Example Bank", "cheque", "****1001", null, null), CancellationToken.None);
        Assert.True(result.IsSuccess);
        return result.Value.AccountId;
    }

    private async Task ImportAsync(Guid accountId, int number, bool withFile)
    {
        await using var scope = _services.CreateAsyncScope();
        _user.Id = new UserId(OwnerId);
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<ImportStatementCommand, ImportStatementResult>>();
        var command = new ImportStatementCommand(
            accountId,
            [new ImportRow(new DateOnly(2026, 10, number), null, "statement", "Corner Grocer " + number, -10m, 1000m - number)],
            new DateOnly(2026, 10, number),
            1000m - number,
            number,
            1000m,
            withFile ? "cheque-nov.pdf" : null,
            withFile ? "application/pdf" : null,
            withFile ? Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("pdf-" + number)) : null);
        var result = await handler.Handle(command, CancellationToken.None);
        Assert.True(result.IsSuccess);
    }

    private async Task<IReadOnlyList<StatementListItemDto>> ListAsync(Guid? userId = null)
    {
        await using var scope = _services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<IScopedQueryHandler<ListStatementsQuery, IReadOnlyList<StatementListItemDto>>>();
        return await handler.Handle(new ListStatementsQuery(null), Scope(userId ?? OwnerId), CancellationToken.None);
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
