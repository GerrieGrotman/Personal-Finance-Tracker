using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Domain.Transactions;

namespace FinanceApp.Ledger.Application.Slices.ShareAccount;

internal sealed class ShareAccountCommandHandler(
    IAccountRepository accounts,
    IAccountShareRepository shares,
    IUnitOfWork unitOfWork,
    ICurrentUser user) : ICommandHandler<ShareAccountCommand, ShareAccountResult>
{
    public async Task<Result<ShareAccountResult>> Handle(ShareAccountCommand command, CancellationToken cancellationToken)
    {
        var account = await accounts.GetAsync(new AccountId(command.AccountId), cancellationToken);
        if (account is null || account.OwnerId != user.Id)
        {
            return TransactionErrors.NotOwned;
        }

        var level = command.Level.Trim().ToLowerInvariant() switch
        {
            "totals" => 1,
            "transactions" => 2,
            _ => 0
        };
        if (level == 0)
        {
            return new Error("Ledger.Account.ShareLevelUnknown", "Share level is totals or transactions.");
        }

        await shares.SaveAsync(account.Id.Value, command.GranteeUserId, level, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        return new ShareAccountResult(account.Id.Value, level);
    }
}
