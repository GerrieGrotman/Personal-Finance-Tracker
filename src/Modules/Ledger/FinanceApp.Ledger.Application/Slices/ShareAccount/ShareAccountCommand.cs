using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Ledger.Application.Slices.ShareAccount;

[RequiresRight(Right.ManageAccounts)]
internal sealed record ShareAccountCommand(Guid AccountId, Guid GranteeUserId, string Level) : ICommand<ShareAccountResult>;

internal sealed record ShareAccountResult(Guid AccountId, int Level);
