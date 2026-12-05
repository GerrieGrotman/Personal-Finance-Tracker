using FinanceApp.Ledger.Domain.Accounts;

namespace FinanceApp.Ledger.Application.Ports;

internal interface IAccountRepository
{
    Task AddAsync(Account account, CancellationToken cancellationToken);
}

internal interface IUnitOfWork
{
    Task CommitAsync(CancellationToken cancellationToken);
}
