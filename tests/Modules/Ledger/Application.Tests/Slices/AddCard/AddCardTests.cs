using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.AddCard;
using FinanceApp.Ledger.Domain.Accounts;
using FinanceApp.Ledger.Domain.Cards;

namespace FinanceApp.Ledger.Application.Tests.Slices.AddCard;

public class AddCardTests
{
    [Fact]
    public async Task Adding_a_card_rejects_anything_but_four_digits()
    {
        var owner = new UserId(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        var account = Account.Open(
            new AccountId(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")),
            "Owner cheque", "Example Bank", AccountType.Cheque, "****1001", Money.Of(10m),
            new DateOnly(2026, 3, 1), owner, DateTimeOffset.UnixEpoch).Value;
        var accounts = new FakeAccounts(account);
        var handler = new AddCardCommandHandler(accounts, new FakeCards(), new FakeUnitOfWork(), new MutableUser(owner), new SequenceIds(), new FakeProtector());

        var result = await handler.Handle(new AddCardCommand(account.Id.Value, "123456", "Owner card"), CancellationToken.None);

        Assert.Equal(CardErrors.Last4Invalid, result.Error);
    }

    private sealed class FakeAccounts(Account account) : IAccountRepository
    {
        public Task AddAsync(Account added, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<Account?> GetAsync(AccountId id, CancellationToken cancellationToken) => Task.FromResult<Account?>(account);
    }

    private sealed class FakeCards : ICardRepository
    {
        public Task AddAsync(Card card, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<Card?> GetAsync(CardId id, CancellationToken cancellationToken) => Task.FromResult<Card?>(null);
        public Task SaveAsync(Card card, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class MutableUser(UserId id) : ICurrentUser
    {
        public UserId Id { get; } = id;
        public bool IsAppOwner => false;
    }

    private sealed class SequenceIds : IIdGenerator
    {
        public Guid NewGuid() => Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    }
}
