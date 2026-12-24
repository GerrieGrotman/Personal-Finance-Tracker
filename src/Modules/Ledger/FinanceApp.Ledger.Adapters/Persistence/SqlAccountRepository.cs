using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Domain.Accounts;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Persistence;

internal sealed class SqlAccountRepository(LedgerDbContext db, INumberProtector protector) : IAccountRepository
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
            Last4 = account.Last4,
            EncryptedNumber = account.FullNumber is null ? null : protector.Protect(account.FullNumber),
            OpeningBalance = account.OpeningBalance?.Amount,
            OpeningDate = account.OpeningDate,
            OwnerId = account.OwnerId.Value
        });
        return Task.CompletedTask;
    }

    public async Task<Account?> GetAsync(AccountId id, CancellationToken cancellationToken)
    {
        var row = await db.Accounts.AsNoTracking().FirstOrDefaultAsync(account => account.Id == id.Value, cancellationToken);
        if (row is null)
        {
            return null;
        }

        return Account.Restore(
            new AccountId(row.Id),
            row.DisplayName,
            row.Institution,
            ParseType(row.Type),
            row.MaskedNumber,
            row.OpeningBalance is decimal opening ? Money.Of(opening) : null,
            row.OpeningDate,
            new UserId(row.OwnerId));
    }

    private static AccountType ParseType(string type) => type switch
    {
        "Credit card" => AccountType.CreditCard,
        "Savings" => AccountType.Savings,
        "Home loan" => AccountType.HomeLoan,
        "Vehicle finance" => AccountType.VehicleFinance,
        "Investment or RA" => AccountType.InvestmentOrRa,
        "Cash" => AccountType.Cash,
        _ => AccountType.Cheque
    };
}

internal sealed class EfUnitOfWork(LedgerDbContext db) : IUnitOfWork
{
    public Task CommitAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);
}
