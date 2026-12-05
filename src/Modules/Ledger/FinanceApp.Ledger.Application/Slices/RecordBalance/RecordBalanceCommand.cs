using FinanceApp.BuildingBlocks.Application;

namespace FinanceApp.Ledger.Application.Slices.RecordBalance;

[RequiresRight(Right.ManageAccounts)]
internal sealed record RecordBalanceCommand(Guid AccountId, DateOnly Date, decimal Balance) : ICommand<RecordBalanceResult>;

internal sealed record RecordBalanceResult(Guid AccountId, DateOnly Date);
