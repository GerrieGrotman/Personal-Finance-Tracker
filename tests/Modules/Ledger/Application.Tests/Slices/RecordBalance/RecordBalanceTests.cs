using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.RecordBalance;
using FinanceApp.Ledger.Domain.Accounts;
using FinanceApp.Ledger.Domain.Transactions;

namespace FinanceApp.Ledger.Application.Tests.Slices.RecordBalance;

public class RecordBalanceTests
{
    private readonly Account _account = Account.Open(
        new AccountId(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa")),
        "Cash tin", "Home", AccountType.Cash, "****1001", Money.Of(100m),
        new DateOnly(2026, 3, 1), new UserId(Guid.Parse("11111111-1111-1111-1111-111111111111")),
        new DateTimeOffset(2026, 12, 5, 8, 0, 0, TimeSpan.Zero)).Value;

    [Fact]
    public async Task A_manual_balance_is_stored_once_for_the_owner()
    {
        var snapshots = new FakeSnapshots();
        var handler = new RecordBalanceCommandHandler(new FakeAccounts(_account), snapshots, new FakeUnitOfWork(), new FixedUser(_account.OwnerId));
        var command = new RecordBalanceCommand(_account.Id.Value, new DateOnly(2026, 10, 31), 80m);

        var first = await handler.Handle(command, CancellationToken.None);
        var second = await handler.Handle(command, CancellationToken.None);
        var stranger = await new RecordBalanceCommandHandler(new FakeAccounts(_account), snapshots, new FakeUnitOfWork(), new FixedUser(new UserId(Guid.Parse("22222222-2222-2222-2222-222222222222"))))
            .Handle(command, CancellationToken.None);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Equal(TransactionErrors.NotOwned, stranger.Error);
        Assert.Equal((new DateOnly(2026, 10, 31), 80m, SnapshotSource.Manual), Assert.Single(snapshots.Rows));
    }

    private sealed class FakeAccounts(Account account) : IAccountRepository
    {
        public Task AddAsync(Account item, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<Account?> GetAsync(AccountId id, CancellationToken cancellationToken) => Task.FromResult(account.Id == id ? account : null);
    }

    private sealed class FakeSnapshots : IBalanceSnapshotRepository
    {
        public List<(DateOnly Date, decimal Balance, SnapshotSource Source)> Rows { get; } = [];

        public Task UpsertAsync(Guid accountId, DateOnly date, decimal balance, SnapshotSource source, CancellationToken cancellationToken)
        {
            var index = Rows.FindIndex(row => row.Date == date);
            if (index < 0)
            {
                Rows.Add((date, balance, source));
            }
            else
            {
                Rows[index] = (date, balance, source);
            }

            return Task.CompletedTask;
        }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }

    private sealed class FixedUser(UserId id) : ICurrentUser
    {
        public UserId Id { get; } = id;
        public bool IsAppOwner => false;
    }
}
