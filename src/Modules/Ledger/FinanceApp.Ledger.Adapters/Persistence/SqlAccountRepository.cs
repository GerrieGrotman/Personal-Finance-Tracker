using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Domain.Accounts;

namespace FinanceApp.Ledger.Adapters.Persistence;

internal sealed class SqlAccountRepository(LedgerDbContext db) : IAccountRepository
{
    public Task AddAsync(Account account, CancellationToken cancellationToken)
    {
        db.Accounts.Add(new AccountRow
        {
            Id = account.Id.Value,
            DisplayName = account.DisplayName,
            Institution = account.Institution,
            Type = account.Type.ToDisplayName(),
            MaskedNumber = account.MaskedNumber,
            OpeningBalance = account.OpeningBalance.Amount,
            OpeningDate = account.OpeningDate,
            OwnerId = account.OwnerId.Value
        });
        return Task.CompletedTask;
    }
}

internal sealed class EfUnitOfWork(LedgerDbContext db) : IUnitOfWork
{
    public Task CommitAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
