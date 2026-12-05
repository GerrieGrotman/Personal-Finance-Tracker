using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Contracts;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.ImportStatement;
using FinanceApp.Ledger.Contracts.Events;
using FinanceApp.Ledger.Domain.Accounts;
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
    }

    [Fact]
    public async Task Importing_into_someone_elses_account_is_rejected()
    {
        var handler = Handler(new UserId(Guid.Parse("22222222-2222-2222-2222-222222222222")));

        var result = await handler.Handle(Sample(), CancellationToken.None);

        Assert.Equal(TransactionErrors.NotOwned, result.Error);
        Assert.Empty(_transactions.Added);
    }

    private ImportStatementCommandHandler Handler(UserId? user = null) => new(
        _accounts, _transactions, _outbox, new FakeUnitOfWork(), _classifier,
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
