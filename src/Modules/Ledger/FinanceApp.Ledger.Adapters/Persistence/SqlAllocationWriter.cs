using FinanceApp.Ledger.Contracts;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.Ledger.Adapters.Persistence;

internal sealed class SqlAllocationWriter(LedgerDbContext db) : IAllocationWriter
{
    public async Task AssignAsync(Guid transactionId, Guid accountId, CancellationToken cancellationToken)
    {
        var transaction = await db.Transactions.FirstOrDefaultAsync(row => row.Id == transactionId, cancellationToken);
        if (transaction is null)
        {
            return;
        }

        transaction.CategoryId = accountId;
        var existing = await db.Allocations.Where(row => row.TransactionId == transactionId).ToListAsync(cancellationToken);
        db.Allocations.RemoveRange(existing);
        db.Allocations.Add(new AllocationRow
        {
            Id = Guid.NewGuid(),
            TransactionId = transactionId,
            AccountId = accountId,
            Amount = transaction.Amount,
            Source = "triage"
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<decimal?> AmountAsync(Guid transactionId, CancellationToken cancellationToken)
    {
        var transaction = await db.Transactions.AsNoTracking().FirstOrDefaultAsync(row => row.Id == transactionId, cancellationToken);
        return transaction?.Amount;
    }

    public async Task<string?> ReplaceAsync(Guid transactionId, IReadOnlyList<AllocationLine> lines, CancellationToken cancellationToken)
    {
        var transaction = await db.Transactions.FirstOrDefaultAsync(row => row.Id == transactionId, cancellationToken);
        if (transaction is null)
        {
            return "That transaction was not found.";
        }

        if (lines.Count == 0 || lines.Sum(line => line.Amount) != transaction.Amount)
        {
            return "Allocations must add up to the transaction amount.";
        }

        var existing = await db.Allocations.Where(row => row.TransactionId == transactionId).ToListAsync(cancellationToken);
        db.Allocations.RemoveRange(existing);
        foreach (var line in lines)
        {
            db.Allocations.Add(new AllocationRow
            {
                Id = Guid.NewGuid(),
                TransactionId = transactionId,
                AccountId = line.AccountId,
                Amount = line.Amount,
                SlipLineId = line.SlipLineId,
                Source = line.SlipLineId is null ? "split" : "slip",
                Percentage = line.Percentage,
                Note = line.Note
            });
        }

        transaction.CategoryId = lines.OrderByDescending(line => Math.Abs(line.Amount)).First().AccountId;
        await db.SaveChangesAsync(cancellationToken);
        return null;
    }
}
