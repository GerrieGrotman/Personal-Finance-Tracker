using FinanceApp.BuildingBlocks.Application;
using FinanceApp.Ledger.Contracts;

namespace FinanceApp.Ledger.Application.Slices.SplitTransaction;

[RequiresRight(Right.ManageAccounts)]
internal sealed record SplitTransactionCommand(Guid TransactionId, IReadOnlyList<AllocationLine> Lines) : ICommand<SplitTransactionResult>;

internal sealed record SplitTransactionResult(Guid TransactionId, int Lines);
