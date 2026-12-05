using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Contracts;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.AddAccount;
using FinanceApp.Ledger.Contracts.Events;
using FinanceApp.Ledger.Domain.Accounts;

namespace FinanceApp.Ledger.Application.Tests.Slices.AddAccount;

public class AddAccountTests
{
    private readonly FakeAccounts _accounts = new();
    private readonly FakeOutbox _outbox = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly MutableUser _user = new(Guid.Parse("11111111-1111-1111-1111-111111111111"));
    private readonly SequenceIds _ids = new();

    private AddAccountCommandHandler Handler => new(
        _accounts,
        _unitOfWork,
        _outbox,
        _user,
        new FixedClock(new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero)),
        _ids,
        new FixedCorrelation(Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb")));

    [Fact]
    public async Task Adding_an_account_persists_it_for_its_owner_and_enqueues_AccountChanged()
    {
        var result = await Handler.Handle(Sample(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(_ids.First, result.Value.AccountId);
        var saved = Assert.Single(_accounts.Added);
        Assert.Equal("Owner cheque", saved.DisplayName);
        Assert.Equal(_user.Id, saved.OwnerId);
        Assert.Equal(1, _unitOfWork.Commits);
        var queued = Assert.Single(_outbox.Enqueued.OfType<AccountChangedEvent>());
        Assert.Equal(saved.Id.Value, queued.AccountId);
        Assert.Equal(saved.DisplayName, queued.DisplayName);
        Assert.Equal(_user.Id.Value, queued.OwnerId);
    }

    [Fact]
    public void Adding_an_account_with_a_blank_display_name_fails_validation()
    {
        var validator = new AddAccountValidator();
        var command = Sample() with { DisplayName = "  " };

        var result = validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.PropertyName == nameof(AddAccountCommand.DisplayName));
    }

    [Fact]
    public async Task Adding_an_account_with_a_full_number_fails_with_NumberNotMasked()
    {
        var result = await Handler.Handle(Sample() with { MaskedNumber = "1234567890123456" }, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(AccountErrors.NumberNotMasked, result.Error);
        Assert.Empty(_accounts.Added);
        Assert.Empty(_outbox.Enqueued);
        Assert.Equal(0, _unitOfWork.Commits);
    }

    private static AddAccountCommand Sample() => new(
        "Owner cheque",
        "Example Bank",
        "cheque",
        "****1001",
        2000.00m,
        new DateOnly(2026, 3, 1));

    private sealed class FakeAccounts : IAccountRepository
    {
        public List<Account> Added { get; } = [];

        public Task AddAsync(Account account, CancellationToken cancellationToken)
        {
            Added.Add(account);
            return Task.CompletedTask;
        }

        public Task<Account?> GetAsync(AccountId id, CancellationToken cancellationToken) =>
            Task.FromResult(Added.SingleOrDefault(account => account.Id == id));
    }

    private sealed class FakeOutbox : IIntegrationEventOutbox
    {
        public List<IIntegrationEvent> Enqueued { get; } = [];

        public Task EnqueueAsync(IIntegrationEvent integrationEvent, CancellationToken cancellationToken)
        {
            Enqueued.Add(integrationEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int Commits { get; private set; }

        public Task CommitAsync(CancellationToken cancellationToken)
        {
            Commits++;
            return Task.CompletedTask;
        }
    }

    private sealed class MutableUser(Guid id) : ICurrentUser
    {
        public UserId Id { get; } = new(id);

        public bool IsAppOwner { get; set; }
    }

    private sealed class FixedClock(DateTimeOffset now) : IClock
    {
        public DateTimeOffset UtcNow => now;
    }

    private sealed class SequenceIds : IIdGenerator
    {
        public Guid First { get; } = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

        public Guid Second { get; } = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

        private int _n;

        public Guid NewGuid()
        {
            _n++;
            return _n == 1 ? First : Second;
        }
    }

    private sealed class FixedCorrelation(Guid current) : ICorrelationId
    {
        public Guid Current { get; } = current;
    }
}
