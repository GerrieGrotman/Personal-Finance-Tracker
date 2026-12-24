using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Contracts;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Documents.Contracts;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Domain.Statements;
using FinanceApp.Ledger.Application.Slices.ImportStatement;
using FinanceApp.Ledger.Contracts.Events;
using FinanceApp.Ledger.Domain.Accounts;
using FinanceApp.Ledger.Domain.Cards;
using FinanceApp.Ledger.Domain.Transactions;

namespace FinanceApp.Ledger.Application.Tests.Slices.ImportStatement;

public class ImportStatementTests
{
    private readonly Account _account = Account.Open(
        new AccountId(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")),
        "Owner cheque", "Example Bank", AccountType.Cheque, "****1001", Money.Of(2000m),
        new DateOnly(2026, 3, 1), new UserId(Guid.Parse("11111111-1111-1111-1111-111111111111")),
        new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero)).Value;

    private readonly FakeAccounts _accounts = new();
    private readonly FakeTransactions _transactions = new();
    private readonly FakeOutbox _outbox = new();
    private readonly FakeClassifier _classifier = new();
    private readonly FakeStatements _statements = new();
    private readonly MemoryFiles _files = new();

    public ImportStatementTests() => _accounts.Added.Add(_account);

    [Fact]
    public async Task Importing_the_same_rows_twice_adds_them_once()
    {
        var handler = Handler();
        var command = Sample();

        var first = await handler.Handle(command, CancellationToken.None);
        var second = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(1, first.Value.Added);
        Assert.Equal(0, second.Value.Added);
        Assert.Equal(1, second.Value.AlreadyThere);
        Assert.Single(_transactions.Added);
        Assert.Single(_outbox.Enqueued.OfType<TransactionsRecordedEvent>());
        Assert.Single(_classifier.Rows);
        Assert.Null(_transactions.Added[0].Moment.Time);
        Assert.Equal(CardChannel.Unknown, _transactions.Added[0].Channel);
    }

    [Fact]
    public async Task Import_resolves_the_card_kind_and_closing_balance_once()
    {
        var card = Card.Add(new CardId(Guid.NewGuid()), _account.Id, _account.OwnerId, "1001", "Household card").Value;
        var snapshots = new FakeSnapshots();
        var handler = new ImportStatementCommandHandler(
            _accounts, _transactions, new FakeCards(card), snapshots, _statements, _files, _outbox, new FakeUnitOfWork(), _classifier,
            new FakeCategories(), new FakeAllocations(_transactions),
            new MutableUser(_account.OwnerId),
            new FixedClock(new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero)),
            new SequenceIds(),
            new FixedCorrelation());
        var command = new ImportStatementCommand(
            _account.Id.Value,
            [
                new ImportRow(new DateOnly(2026, 10, 15), null, "statement", "Corner Grocer", -80m, 1920m, "****1001", null, null),
                new ImportRow(new DateOnly(2026, 10, 16), null, "statement", "Cash shop", -10m, 1910m, null, "cash", null),
                new ImportRow(new DateOnly(2026, 10, 17), null, "statement", "Interest", -12m, 1898m, null, null, "interest-charged"),
                new ImportRow(new DateOnly(2026, 10, 18), null, "statement", "Mystery", -5m, 1893m, "9999", null, null)
            ],
            new DateOnly(2026, 10, 31),
            1893m);

        var first = await handler.Handle(command, CancellationToken.None);
        var second = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(4, first.Value.Added);
        Assert.Equal(4, second.Value.AlreadyThere);
        Assert.Equal(CardChannel.Card, _transactions.Added[0].Channel);
        Assert.Equal(card.Id.Value, _transactions.Added[0].CardId);
        Assert.Equal("1001", _transactions.Added[0].CardLast4);
        Assert.Equal(CardChannel.Cash, _transactions.Added[1].Channel);
        Assert.Equal(TransactionKind.InterestCharged, _transactions.Added[2].Kind);
        Assert.Equal(CardChannel.Unknown, _transactions.Added[3].Channel);
        Assert.Equal((new DateOnly(2026, 10, 31), 1893m), Assert.Single(snapshots.Rows));
    }

    [Fact]
    public async Task Importing_into_someone_elses_account_is_rejected()
    {
        var handler = Handler(new UserId(Guid.Parse("22222222-2222-2222-2222-222222222222")));

        var result = await handler.Handle(Sample(), CancellationToken.None);

        Assert.Equal(TransactionErrors.NotOwned, result.Error);
        Assert.Empty(_transactions.Added);
    }

    [Fact]
    public async Task Importing_with_a_file_stores_the_original_once()
    {
        var handler = Handler();
        var bytes = "statement-one"u8.ToArray();
        var command = Sample() with
        {
            ClosingDate = new DateOnly(2026, 10, 31),
            ClosingBalance = 1920m,
            StatementNumber = 20,
            FileName = "cheque-oct.pdf",
            ContentType = "application/pdf",
            ContentBase64 = Convert.ToBase64String(bytes)
        };

        var first = await handler.Handle(command, CancellationToken.None);
        var second = await handler.Handle(command, CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Equal(1, _files.Saves);
        Assert.Equal(2, _statements.Files.Count);
        Assert.Equal("cheque-oct.pdf", _statements.Files[0].FileName);
        Assert.Equal(_statements.Files[0].FileId, _statements.Files[1].FileId);
        Assert.Equal(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes)).ToLowerInvariant(), _statements.Files[0].FileHash);
    }

    [Fact]
    public async Task Importing_a_file_when_the_store_is_not_configured_is_rejected()
    {
        _files.IsConfigured = false;
        var handler = Handler();
        var command = Sample() with
        {
            ClosingDate = new DateOnly(2026, 10, 31),
            ClosingBalance = 1920m,
            FileName = "cheque-oct.pdf",
            ContentType = "application/pdf",
            ContentBase64 = Convert.ToBase64String("statement-one"u8.ToArray())
        };

        var result = await handler.Handle(command, CancellationToken.None);

        Assert.Equal(StatementErrors.StoreNotConfigured.Code, result.Error.Code);
        Assert.Contains("Drive:AccessToken", result.Error.Message, StringComparison.Ordinal);
        Assert.Empty(_statements.Files);
        Assert.Equal(0, _files.Saves);
    }

    private ImportStatementCommandHandler Handler(UserId? user = null) => new(
        _accounts, _transactions, new FakeCards(), new FakeSnapshots(), _statements, _files, _outbox, new FakeUnitOfWork(), _classifier,
        new FakeCategories(), new FakeAllocations(_transactions),
        new MutableUser(user ?? _account.OwnerId),
        new FixedClock(new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero)),
        new SequenceIds(),
        new FixedCorrelation());

    private ImportStatementCommand Sample() => new(
        _account.Id.Value,
        [new ImportRow(new DateOnly(2026, 10, 15), new TimeOnly(0, 0), "unknown", "Corner Grocer", -80m, 1920m)]);

    private sealed class FakeAccounts : IAccountRepository
    {
        public List<Account> Added { get; } = [];
        public Task AddAsync(Account account, CancellationToken cancellationToken) { Added.Add(account); return Task.CompletedTask; }
        public Task<Account?> GetAsync(AccountId id, CancellationToken cancellationToken) => Task.FromResult(Added.SingleOrDefault(account => account.Id == id));
    }

    private sealed class FakeTransactions : ITransactionRepository
    {
        public List<LedgerTransaction> Added { get; } = [];
        public Task AddAsync(LedgerTransaction transaction, CancellationToken cancellationToken) { Added.Add(transaction); return Task.CompletedTask; }
        public Task<LedgerTransaction?> GetAsync(Guid transactionId, CancellationToken cancellationToken) =>
            Task.FromResult(Added.SingleOrDefault(item => item.Id.Value == transactionId));
        public Task SaveAsync(LedgerTransaction transaction, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<HashSet<string>> ExistingFingerprintsAsync(Guid accountId, IReadOnlyCollection<string> fingerprints, CancellationToken cancellationToken) =>
            Task.FromResult(Added.Select(item => item.Fingerprint).ToHashSet(StringComparer.Ordinal));
    }

    private sealed class FakeCards(params Card[] cards) : ICardRepository
    {
        public Task AddAsync(Card card, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<Card?> GetAsync(CardId id, CancellationToken cancellationToken) => Task.FromResult(cards.SingleOrDefault(card => card.Id == id));
        public Task SaveAsync(Card card, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<IReadOnlyList<Card>> ListActiveForAccountAsync(AccountId accountId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Card>>(cards.Where(card => card.AccountId == accountId && card.IsActive).ToArray());
    }

    private sealed class FakeStatements : IStatementRepository
    {
        public List<StatementFileMeta> Files { get; } = [];

        public Task<Guid> UpsertAsync(Guid id, Guid accountId, int? statementNumber, DateOnly closingDate, decimal? openingBalance, decimal closingBalance, StatementFileMeta? file, CancellationToken cancellationToken)
        {
            if (file is not null)
            {
                Files.Add(file);
            }

            return Task.FromResult(id);
        }

        public Task<StatementFileMeta?> FindByHashAsync(string fileHash, CancellationToken cancellationToken) =>
            Task.FromResult(Files.FirstOrDefault(file => file.FileHash == fileHash));
    }

    private sealed class MemoryFiles : IStatementFileStore
    {
        public bool IsConfigured { get; set; } = true;
        public string Provider => "memory";
        public string NotConfiguredMessage =>
            "Google Drive is not configured. Set Documents:FileStore=Drive, Drive:FolderId and Drive:AccessToken. The file was not stored.";
        public int Saves { get; private set; }

        public Task<StoredStatementFile> SaveAsync(Stream content, string folder, string fileName, string contentType, CancellationToken cancellationToken)
        {
            Saves++;
            return Task.FromResult(new StoredStatementFile(Provider, "mem-" + Saves.ToString(System.Globalization.CultureInfo.InvariantCulture), content.Length));
        }

        public Task<StatementFileContent?> OpenAsync(string fileId, CancellationToken cancellationToken) =>
            Task.FromResult<StatementFileContent?>(null);
    }

    private sealed class FakeCategories : ICategorisationQueries
    {
        public Task<IReadOnlyList<CategoryCatalogueItem>> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CategoryCatalogueItem>>([]);
    }

    private sealed class FakeAllocations(FakeTransactions transactions) : FinanceApp.Ledger.Contracts.IAllocationWriter
    {
        public Task AssignAsync(Guid transactionId, Guid accountId, CancellationToken cancellationToken)
        {
            transactions.Added.Single(item => item.Id.Value == transactionId).AssignCategory(accountId);
            return Task.CompletedTask;
        }

        public Task<string?> ReplaceAsync(Guid transactionId, IReadOnlyList<FinanceApp.Ledger.Contracts.AllocationLine> lines, CancellationToken cancellationToken) =>
            Task.FromResult<string?>(null);

        public Task<decimal?> AmountAsync(Guid transactionId, CancellationToken cancellationToken) => Task.FromResult<decimal?>(null);
    }

    private sealed class FakeSnapshots : IBalanceSnapshotRepository
    {
        public List<(DateOnly Date, decimal Balance)> Rows { get; } = [];

        public Task UpsertAsync(Guid accountId, DateOnly date, decimal balance, SnapshotSource source, CancellationToken cancellationToken)
        {
            var index = Rows.FindIndex(row => row.Date == date);
            if (index < 0)
            {
                Rows.Add((date, balance));
            }
            else if (Rows[index].Balance != balance)
            {
                Rows[index] = (date, balance);
            }

            return Task.CompletedTask;
        }
    }

    private sealed class FakeOutbox : IIntegrationEventOutbox
    {
        public List<IIntegrationEvent> Enqueued { get; } = [];
        public Task EnqueueAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken) { Enqueued.Add(integrationEvent); return Task.CompletedTask; }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FakeClassifier : ICategorisationApi
    {
        public List<TransactionToClassify> Rows { get; } = [];
        public Task ClassifyAsync(IReadOnlyList<TransactionToClassify> rows, CancellationToken cancellationToken) { Rows.AddRange(rows); return Task.CompletedTask; }
        public Task ProposeItemRuleAsync(string token, Guid chartId, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class MutableUser(UserId id) : ICurrentUser
    {
        public UserId Id { get; } = id;
        public bool IsAppOwner => false;
    }

    private sealed class FixedClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow => now;
    }

    private sealed class SequenceIds : IIdGenerator
    {
        public Guid NewGuid() => Guid.NewGuid();
    }

    private sealed class FixedCorrelation : ICorrelationId
    {
        public Guid Current { get; } = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    }
}
