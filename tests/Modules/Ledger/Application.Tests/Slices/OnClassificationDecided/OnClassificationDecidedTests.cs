using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts.Events;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Application.Slices.OnClassificationDecided;
using FinanceApp.Ledger.Domain.Transactions;

namespace FinanceApp.Ledger.Application.Tests.Slices.OnClassificationDecided;

public class OnClassificationDecidedTests
{
    [Fact]
    public async Task The_category_is_written_once_and_a_repeat_does_not_replace_it()
    {
        var owner = new UserId(Guid.Parse("11111111-1111-1111-1111-111111111111"));
        var account = new AccountId(Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"));
        var transaction = LedgerTransaction.Record(
            new TransactionId(Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc")),
            account,
            owner,
            new DateOnly(2026, 10, 15),
            null,
            TimeSource.Statement,
            "Corner Grocer",
            -80m,
            1920m).Value;
        var repository = new FakeTransactions(transaction);
        var handler = new OnClassificationDecidedHandler(repository, new FakeUnitOfWork());
        var groceries = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa01");
        var income = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaa02");

        await handler.Handle(Decision(transaction.Id.Value, groceries), CancellationToken.None);
        await handler.Handle(Decision(transaction.Id.Value, income), CancellationToken.None);

        Assert.Equal(groceries, transaction.CategoryId);
        Assert.Equal(1, repository.Saves);
    }

    private static ClassificationDecidedEvent Decision(Guid transactionId, Guid categoryId) =>
        new(Guid.NewGuid(), DateTimeOffset.UnixEpoch, Guid.NewGuid(), transactionId, categoryId, 2);

    private sealed class FakeTransactions(LedgerTransaction transaction) : ITransactionRepository
    {
        public int Saves { get; private set; }

        public Task AddAsync(LedgerTransaction item, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<LedgerTransaction?> GetAsync(Guid transactionId, CancellationToken cancellationToken) =>
            Task.FromResult(transaction.Id.Value == transactionId ? transaction : null);

        public Task SaveAsync(LedgerTransaction item, CancellationToken cancellationToken)
        {
            Saves++;
            return Task.CompletedTask;
        }

        public Task<HashSet<string>> ExistingFingerprintsAsync(Guid accountId, IReadOnlyCollection<string> fingerprints, CancellationToken cancellationToken) =>
            Task.FromResult(new HashSet<string>());
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
