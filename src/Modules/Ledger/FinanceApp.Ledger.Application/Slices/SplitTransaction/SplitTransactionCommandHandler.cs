using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Domain.Transactions;

namespace FinanceApp.Ledger.Application.Slices.SplitTransaction;

internal sealed class SplitTransactionCommandHandler(ITransactionRepository transactions, IAllocationWriter allocations, ICurrentUser user)
    : ICommandHandler<SplitTransactionCommand, SplitTransactionResult>
{
    public async Task<Result<SplitTransactionResult>> Handle(SplitTransactionCommand command, CancellationToken cancellationToken)
    {
        var transaction = await transactions.GetAsync(command.TransactionId, cancellationToken);
        if (transaction is null || transaction.OwnerId != user.Id)
        {
            return new Error("Ledger.Split.NotFound", "That transaction was not found.");
        }

        if (command.Lines.Sum(line => line.Amount) != transaction.Amount.Amount)
        {
            return new Error("Ledger.Split.Total", "Allocations must add up to the transaction amount.");
        }

        var error = await allocations.ReplaceAsync(command.TransactionId, command.Lines, cancellationToken);
        if (error is not null)
        {
            return new Error("Ledger.Split.Total", error);
        }

        return new SplitTransactionResult(command.TransactionId, command.Lines.Count);
    }
}
