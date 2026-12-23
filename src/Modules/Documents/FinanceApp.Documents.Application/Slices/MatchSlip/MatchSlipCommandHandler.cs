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
    private static readonly Guid Unallocated = Guid.Parse("00000000-0000-0000-0000-0000000000a1");

    public async Task<Result<MatchSlipResult>> Handle(MatchSlipCommand command, CancellationToken cancellationToken)
    {
        var slip = await slips.GetAsync(command.SlipId, cancellationToken);
        if (slip is null || slip.OwnerId != user.Id.Value)
        {
            return SlipErrors.FileRequired;
        }

        var amount = await allocations.AmountAsync(command.TransactionId, cancellationToken);
        if (amount is null)
        {
            return new Error("Documents.Slip.NoTransaction", "That bank transaction was not found.");
        }

        var sign = amount < 0 ? -1m : 1m;
        var lines = new List<AllocationLine>();
        foreach (var line in slip.Lines)
        {
            lines.Add(new AllocationLine(line.ChartId ?? Unallocated, sign * Math.Abs(line.Amount), line.Id));
        }

        if (slip.Vat != 0)
        {
            var tax = (await chart.ListAsync(cancellationToken)).FirstOrDefault(item => item.Tax)?.CategoryId ?? Unallocated;
            lines.Add(new AllocationLine(tax, sign * Math.Abs(slip.Vat), null));
        }

        if (slip.Discount != 0)
        {
            lines.Add(new AllocationLine(Unallocated, -sign * Math.Abs(slip.Discount), null));
        }

        var error = await allocations.ReplaceAsync(command.TransactionId, lines, cancellationToken);
        if (error is not null)
        {
            return new Error("Documents.Slip.Split", error);
        }

        slip.Match(command.TransactionId);
        await slips.SaveAsync(slip, cancellationToken);
        await slips.CommitAsync(cancellationToken);
        return new MatchSlipResult(slip.Id.Value, command.TransactionId);
    }
}
