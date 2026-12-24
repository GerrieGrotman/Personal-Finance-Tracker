using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Ledger.Application.Ports;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Domain.Transactions;

namespace FinanceApp.Ledger.Application.Slices.SplitTransaction;

internal sealed class SplitTransactionCommandHandler(ITransactionRepository transactions, IAllocationWriter allocations, IUnitOfWork unitOfWork, ICurrentUser user)
    : ICommandHandler<SplitTransactionCommand, SplitTransactionResult>
{
    public async Task<Result<SplitTransactionResult>> Handle(SplitTransactionCommand command, CancellationToken cancellationToken)
    {
        var transaction = await transactions.GetAsync(command.TransactionId, cancellationToken);
        if (transaction is null || transaction.OwnerId != user.Id)
        {
            return new Error("Ledger.Split.NotFound", "That transaction was not found.");
        }

        var described = transaction.DescribeWork(command.StaffPayment, command.WorkNote);
        if (described.IsFailure)
        {
            return described.Error;
        }

        var drafts = command.Lines
            .Select(line => new SplitDraft(line.AccountId, line.Amount, line.Percentage, line.Note, line.SlipLineId))
            .ToArray();
        var resolved = AllocationSplit.Resolve(transaction.Amount.Amount, drafts);
        if (resolved.IsFailure)
        {
            return resolved.Error;
        }

        var lines = resolved.Value
            .Select(line => new AllocationLine(line.AccountId, line.Amount, line.SlipLineId, line.Percentage, line.Note))
            .ToArray();
        var error = await allocations.ReplaceAsync(command.TransactionId, lines, cancellationToken);
        if (error is not null)
        {
            return new Error("Ledger.Split.Total", error);
        }

        var primary = lines
            .Where(line => line.AccountId != AllocationSplit.UnallocatedId)
            .OrderByDescending(line => Math.Abs(line.Amount))
            .FirstOrDefault()
            ?? lines[0];
        transaction.Place(primary.AccountId);
        await transactions.SaveAsync(transaction, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        return new SplitTransactionResult(command.TransactionId, lines.Length);
    }
}
