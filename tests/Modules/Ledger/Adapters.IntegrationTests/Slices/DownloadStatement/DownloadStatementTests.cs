using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.BuildingBlocks.Infrastructure.Endpoints;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Documents.Contracts;
using FinanceApp.Ledger.Adapters.Persistence;
using FinanceApp.Ledger.Adapters.Slices.DownloadStatement;
using FinanceApp.Ledger.Adapters.Slices.ListStatements;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.AddAccount;
using FinanceApp.Ledger.Application.Slices.DownloadStatement;
using FinanceApp.Ledger.Application.Slices.ImportStatement;
using FinanceApp.Ledger.Application.Slices.ListStatements;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Api;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceApp.Ledger.Adapters.IntegrationTests.Slices.DownloadStatement;

public sealed class DownloadStatementTests : IDisposable
{
    private static readonly Guid OwnerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly ServiceProvider _services;
    private readonly MutableUser _user = new();
    private readonly MemoryStatementFileStore _files = new();

    public DownloadStatementTests()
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
        services.AddSingleton<IStatementFileStore>(_files);
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        services.AddScoped<IIntegrationEventOutbox, EfLedgerOutbox>();
        services.AddSingleton<ICategorisationApi>(new FakeClassifier());
        services.AddSingleton<ICategorisationQueries>(new FakeCategories());
        services.AddScoped<IAllocationWriter, SqlAllocationWriter>();
        services.AddScoped<ICommandHandler<AddAccountCommand, AddAccountResult>, AddAccountCommandHandler>();
        services.AddScoped<ICommandHandler<ImportStatementCommand, ImportStatementResult>, ImportStatementCommandHandler>();
        services.AddScoped<IScopedQueryHandler<ListStatementsQuery, IReadOnlyList<StatementListItemDto>>, ListStatementsQueryHandler>();
        services.AddScoped<IScopedQueryHandler<DownloadStatementQuery, DownloadStatementResult?>, DownloadStatementQueryHandler>();
        services.AddSingleton<IClock>(new FixedClock(new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero)));
        services.AddSingleton<IIdGenerator, GuidIdGenerator>();
        services.AddScoped<ICurrentUser>(_ => _user);
        services.AddSingleton<ICorrelationId>(new FixedCorrelation());
        _services = services.BuildServiceProvider();
        using var scope = _services.CreateScope();
        scope.ServiceProvider.GetRequiredService<LedgerDbContext>().Database.EnsureCreated();
    }

    [Fact]
    public async Task The_owner_downloads_the_original_bytes_filename_and_content_type()
    {
        var accountId = await AddAccountAsync();
        var bytes = "%PDF-statement"u8.ToArray();
        await ImportAsync(accountId, 12, "cheque-dec.pdf", "application/pdf", bytes, withFile: true);
        var statement = Assert.Single(await ListAsync());

        var file = await DownloadAsync(statement.StatementId);

        Assert.NotNull(file);
        Assert.Equal("ok", file.Outcome);
        Assert.Equal(bytes, file.Content);
        Assert.Equal("cheque-dec.pdf", file.FileName);
        Assert.Equal("application/pdf", file.ContentType);

        var endpoint = new DownloadStatementEndpoint(new FileSender(file));
        var response = await endpoint.Handle(
            new EndpointRequest { Route = new Dictionary<string, string> { ["statementId"] = statement.StatementId.ToString() } },
            CancellationToken.None);
        Assert.Equal(200, response.Status);
        Assert.Equal(bytes, response.FileBytes);
        Assert.Equal("cheque-dec.pdf", response.FileName);
        Assert.Equal("application/pdf", response.ContentType);
    }

    [Fact]
    public async Task A_duplicate_file_reuses_the_stored_copy()
    {
        var accountId = await AddAccountAsync();
        var bytes = "same-statement"u8.ToArray();
        await ImportAsync(accountId, 12, "cheque-dec.pdf", "application/pdf", bytes, withFile: true);
        await ImportAsync(accountId, 13, "cheque-dec-copy.pdf", "application/pdf", bytes, withFile: true);

        Assert.Equal(1, _files.Saves);
        var rows = await ListAsync();
        Assert.Equal(2, rows.Count);
        Assert.All(rows, row => Assert.True(row.HasFile));
        var first = await DownloadAsync(rows.Single(row => row.StatementNumber == 12).StatementId);
        var second = await DownloadAsync(rows.Single(row => row.StatementNumber == 13).StatementId);
        Assert.Equal(bytes, first!.Content);
        Assert.Equal(bytes, second!.Content);
    }

    [Fact]
    public async Task Another_user_cannot_download_the_statement()
    {
        var accountId = await AddAccountAsync();
        await ImportAsync(accountId, 12, "cheque-dec.pdf", "application/pdf", "secret-bytes"u8.ToArray(), withFile: true);
        var statement = Assert.Single(await ListAsync());

        var hidden = await DownloadAsync(statement.StatementId, Guid.Parse("22222222-2222-2222-2222-222222222222"));

        Assert.Null(hidden);
    }

    [Fact]
    public async Task A_legacy_statement_without_a_file_reports_that_none_is_stored()
    {
        var accountId = await AddAccountAsync();
        await ImportAsync(accountId, 12, null, null, null, withFile: false);
        var statement = Assert.Single(await ListAsync());

        var file = await DownloadAsync(statement.StatementId);

        Assert.NotNull(file);
        Assert.Equal("missing", file.Outcome);
        Assert.Null(file.Content);

        var endpoint = new DownloadStatementEndpoint(new FileSender(file));
        var response = await endpoint.Handle(
            new EndpointRequest { Route = new Dictionary<string, string> { ["statementId"] = statement.StatementId.ToString() } },
            CancellationToken.None);
        Assert.Equal(404, response.Status);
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

    private async Task ImportAsync(Guid accountId, int number, string? fileName, string? contentType, byte[]? bytes, bool withFile)
    {
        await using var scope = _services.CreateAsyncScope();
        _user.Id = new UserId(OwnerId);
        var handler = scope.ServiceProvider.GetRequiredService<ICommandHandler<ImportStatementCommand, ImportStatementResult>>();
        var result = await handler.Handle(
            new ImportStatementCommand(
                accountId,
                [new ImportRow(new DateOnly(2026, 12, number), null, "statement", "Corner Grocer " + number, -10m, 900m)],
                new DateOnly(2026, 12, number),
                900m,
                number,
                910m,
                withFile ? fileName : null,
                withFile ? contentType : null,
                withFile && bytes is not null ? Convert.ToBase64String(bytes) : null),
            CancellationToken.None);
        Assert.True(result.IsSuccess);
    }

    private async Task<IReadOnlyList<StatementListItemDto>> ListAsync()
    {
        await using var scope = _services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<IScopedQueryHandler<ListStatementsQuery, IReadOnlyList<StatementListItemDto>>>();
        return await handler.Handle(new ListStatementsQuery(null), Scope(OwnerId), CancellationToken.None);
    }

    private async Task<DownloadStatementResult?> DownloadAsync(Guid statementId, Guid? userId = null)
    {
        await using var scope = _services.CreateAsyncScope();
        var handler = scope.ServiceProvider.GetRequiredService<IScopedQueryHandler<DownloadStatementQuery, DownloadStatementResult?>>();
        return await handler.Handle(new DownloadStatementQuery(statementId), Scope(userId ?? OwnerId), CancellationToken.None);
    }

    private static AccessScope Scope(Guid userId) =>
        AccessScope.Create(new UserId(userId), false, [Right.View], null, null, seesAllCategories: true);

    public void Dispose()
    {
        _services.Dispose();
        _connection.Dispose();
    }

    private sealed class FileSender(DownloadStatementResult? file) : ISender
    {
        public Task<Result<TResult>> Send<TResult>(ICommand<TResult> command, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<TResult> Query<TResult>(IQuery<TResult> query, CancellationToken cancellationToken) =>
            Task.FromResult((TResult)(object?)file!);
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
