using FinanceApp.Categorisation.Contracts;
using FinanceApp.Documents.Domain.Slips;
using FinanceApp.Ledger.Contracts;

namespace FinanceApp.Documents.Application.Ports;

internal static class SlipAllocation
{
    public static readonly Guid Unallocated = Guid.Parse("00000000-0000-0000-0000-0000000000a1");

    public static async Task<string?> ReplaceAsync(
        Slip slip,
        Guid transactionId,
        IAllocationWriter allocations,
        ICategorisationQueries chart,
        CancellationToken cancellationToken)
    {
        var amount = await allocations.AmountAsync(transactionId, cancellationToken);
        if (amount is null)
        {
            return "That bank transaction was not found.";
        }

        var sign = amount < 0 ? -1m : 1m;
        var lines = slip.Lines.Select(line => new AllocationLine(line.ChartId ?? Unallocated, sign * Math.Abs(line.Amount), line.Id)).ToList();
        if (slip.Vat != 0)
        {
            var tax = (await chart.ListAsync(cancellationToken)).FirstOrDefault(item => item.Tax)?.CategoryId ?? Unallocated;
            lines.Add(new AllocationLine(tax, sign * Math.Abs(slip.Vat), null));
        }

        if (slip.Discount != 0)
        {
            lines.Add(new AllocationLine(Unallocated, -sign * Math.Abs(slip.Discount), null));
        }

        return await allocations.ReplaceAsync(transactionId, lines, cancellationToken);
    }
}
