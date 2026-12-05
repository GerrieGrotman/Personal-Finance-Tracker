using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Domain.Transactions;

namespace FinanceApp.Ledger.Application.Slices.RecordBalance;

internal sealed class RecordBalanceCommandHandler(
    IAccountRepository accounts,
    IBalanceSnapshotRepository snapshots,
    IUnitOfWork unitOfWork,
    ICurrentUser user) : ICommandHandler<RecordBalanceCommand, RecordBalanceResult>
{
    public async Task<Result<RecordBalanceResult>> Handle(RecordBalanceCommand command, CancellationToken cancellationToken)
    {
        var account = await accounts.GetAsync(new AccountId(command.AccountId), cancellationToken);
        if (account is null || account.OwnerId != user.Id)
        {
            return TransactionErrors.NotOwned;
        }

        await snapshots.UpsertAsync(account.Id.Value, command.Date, command.Balance, SnapshotSource.Manual, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        return new RecordBalanceResult(account.Id.Value, command.Date);
    }
}
