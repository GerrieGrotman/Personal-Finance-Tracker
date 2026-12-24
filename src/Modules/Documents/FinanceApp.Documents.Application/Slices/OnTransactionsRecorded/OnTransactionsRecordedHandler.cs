using FinanceApp.Categorisation.Contracts;
using FinanceApp.Documents.Application.Ports;
using FinanceApp.Documents.Domain.Slips;
using FinanceApp.Ledger.Contracts;
using FinanceApp.Ledger.Contracts.Events;

namespace FinanceApp.Documents.Application.Slices.OnTransactionsRecorded;

internal sealed class OnTransactionsRecordedHandler(
    ISlipStore slips,
    ILedgerQueries ledger,
    IAllocationWriter allocations,
    ICategorisationQueries chart)
{
    public const string Name = "OnTransactionsRecorded";

    public async Task Handle(TransactionsRecordedEvent integrationEvent, CancellationToken cancellationToken)
    {
        var unmatched = await slips.ListUnmatchedAsync(cancellationToken);
        foreach (var recorded in integrationEvent.Transactions)
        {
            var transaction = await ledger.FindTransactionAsync(recorded.TransactionId, cancellationToken);
            if (transaction is null)
            {
                continue;
            }

            var matches = unmatched
                .Where(slip => slip.OwnerId == transaction.OwnerId && slip.MatchedTransactionId is null)
                .Select(slip => (Slip: slip, Candidates: SlipMatch.Suggest(
                    slip.Total,
                    slip.CapturedOn,
                    slip.Supplier,
                    slip.CardLast4,
                    [new SlipMatchRow(transaction.TransactionId, transaction.Date, transaction.Description, transaction.Amount, transaction.CardLast4)])))
                .Where(item => item.Candidates.Count == 1)
                .ToArray();
            if (matches.Length != 1)
            {
                continue;
            }

            var slip = matches[0].Slip;
            var others = unmatched.Where(other => other.Id != slip.Id && other.MatchedTransactionId is null && SlipMatch.Suggest(
                other.Total,
                other.CapturedOn,
                other.Supplier,
                other.CardLast4,
                [new SlipMatchRow(transaction.TransactionId, transaction.Date, transaction.Description, transaction.Amount, transaction.CardLast4)]).Count == 1);
            if (others.Any())
            {
                continue;
            }

            var error = await SlipAllocation.ReplaceAsync(slip, transaction.TransactionId, allocations, chart, cancellationToken);
            if (error is not null)
            {
                continue;
            }

            slip.Match(transaction.TransactionId);
            await slips.SaveAsync(slip, cancellationToken);
        }

        await slips.CommitAsync(cancellationToken);
    }
}
