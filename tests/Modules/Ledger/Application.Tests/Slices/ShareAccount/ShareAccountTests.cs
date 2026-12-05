using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.ShareAccount;
using FinanceApp.Ledger.Domain.Accounts;

namespace FinanceApp.Ledger.Application.Tests.Slices.ShareAccount;

public class ShareAccountTests
{
    [Fact]
    public async Task Sharing_an_account_records_totals_or_transactions()
    {
        var owner = new UserId(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        var account = Account.Open(
            new AccountId(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")),
            "Owner cheque", "Example Bank", AccountType.Cheque, "****1001", Money.Of(10m),
            new DateOnly(2026, 3, 1), owner, DateTimeOffset.UnixEpoch).Value;
        var shares = new FakeShares();
        var handler = new ShareAccountCommandHandler(new FakeAccounts(account), shares, new FakeUnitOfWork(), new MutableUser(owner));

        var result = await handler.Handle(new ShareAccountCommand(account.Id.Value, Guid.Parse("22222222-2222-2222-2222-222222222222"), "totals"), CancellationToken.None);

        Assert.Equal(1, result.Value.Level);
        Assert.Equal(1, shares.Level);
    }

    private sealed class FakeAccounts(Account account) : IAccountRepository
    {
        public Task AddAsync(Account added, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<Account?> GetAsync(AccountId id, CancellationToken cancellationToken) => Task.FromResult<Account?>(account);
    }

    private sealed class FakeShares : IAccountShareRepository
    {
        public int Level { get; private set; }
        public Task SaveAsync(Guid accountId, Guid granteeUserId, int level, CancellationToken cancellationToken)
        {
            Level = level;
            return Task.CompletedTask;
        }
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
}
