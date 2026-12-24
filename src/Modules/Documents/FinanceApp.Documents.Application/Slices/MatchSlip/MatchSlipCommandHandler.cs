using FinanceApp.BuildingBlocks.Application;
using FinanceApp.BuildingBlocks.Domain;
using FinanceApp.Categorisation.Contracts;
using FinanceApp.Documents.Application.Ports;
using FinanceApp.Documents.Domain.Slips;
using FinanceApp.Ledger.Contracts;

namespace FinanceApp.Documents.Application.Slices.MatchSlip;

internal sealed class MatchSlipCommandHandler(ISlipStore slips, IAllocationWriter allocations, ICategorisationQueries chart, ICurrentUser user)
    : ICommandHandler<MatchSlipCommand, MatchSlipResult>
{
    public async Task<Result<MatchSlipResult>> Handle(MatchSlipCommand command, CancellationToken cancellationToken)
    {
        var slip = await slips.GetAsync(command.SlipId, cancellationToken);
        if (slip is null || slip.OwnerId != user.Id.Value)
        {
            return SlipErrors.FileRequired;
        }

        if (slip.MatchedTransactionId == command.TransactionId)
        {
            return new MatchSlipResult(slip.Id.Value, command.TransactionId);
        }

        var error = await SlipAllocation.ReplaceAsync(slip, command.TransactionId, allocations, chart, cancellationToken);
        if (error is not null)
        {
            return new Error(error.Contains("not found", StringComparison.OrdinalIgnoreCase) ? "Documents.Slip.NoTransaction" : "Documents.Slip.Split", error);
        }

        slip.Match(command.TransactionId);
        await slips.SaveAsync(slip, cancellationToken);
        await slips.CommitAsync(cancellationToken);
        return new MatchSlipResult(slip.Id.Value, command.TransactionId);
    }
}
